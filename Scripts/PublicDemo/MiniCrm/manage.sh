#!/usr/bin/env bash
set -euo pipefail
shopt -s inherit_errexit

release_root=${MINICRM_RELEASE_ROOT:-/opt/tripous/minicrm/releases}
state_root=${MINICRM_STATE_ROOT:-/var/lib/tripous/minicrm}
lock_file=${MINICRM_LOCK_FILE:-$state_root/.lifecycle.lock}
health_url=${MINICRM_HEALTH_URL:-http://127.0.0.1:7410/health/ready}
service_user=${MINICRM_SERVICE_USER:-minicrm-demo}
service_group=${MINICRM_SERVICE_GROUP:-minicrm-demo}
service=minicrm-public-demo.service

log() { printf '%s %s\n' "$(date --iso-8601=seconds)" "$*" >&2; }
fail() { log "$*"; exit 1; }

# Installed standalone on the server. Keep in sync with Scripts/release-version.sh.
# Tripous.Seven uses 7.YY.MMDD.N with no leading zero on the combined month and day.
valid_release_version() {
    local version=$1 year month_day sequence
    [[ $version =~ ^7\.([0-9]{2})\.([1-9][0-9]{2,3})\.([1-9][0-9]{0,4})$ ]] || return 1
    year=20${BASH_REMATCH[1]}
    month_day=${BASH_REMATCH[2]}
    sequence=${BASH_REMATCH[3]}
    (( sequence <= 65534 )) || return 1
    date -u -d "$year-$((month_day / 100))-$((month_day % 100))" +%F >/dev/null 2>&1
}

operation=${1:-}
case "$operation:$#" in
    deploy:3|reset:1|rollback:1) ;;
    *) echo "Usage: $0 deploy <package-directory> <version> | reset | rollback" >&2; exit 2 ;;
esac
umask 027
install -d -m 0755 -- "$release_root" "$state_root" "$state_root/generations"
exec 9>"$lock_file"
flock -w 90 9 || fail "Could not acquire the MiniCrm lifecycle lock."

work=$(mktemp -d "$state_root/.manage.XXXXXXXX")
release_stage=
trap 'rm -rf -- "$work"; if [[ -n $release_stage ]]; then rm -rf -- "$release_stage"; fi' EXIT

read_pointer() {
    local target
    [[ -L "$state_root/$1" ]] || return 0
    target=$(readlink -- "$state_root/$1")
    [[ $target =~ ^generations/gen\.[a-zA-Z0-9]+$ && -d "$state_root/$target/data" ]] ||
        fail "Unexpected $1 pointer: $target"
    printf '%s\n' "$target"
}

point() {
    local name=$1 target=$2
    if [[ -n $target ]]; then
        rm -f -- "$work/$name"
        ln -s -- "$target" "$work/$name"
        mv -Tf -- "$work/$name" "$state_root/$name"
    else
        rm -f -- "$state_root/$name"
    fi
}

stop_service() {
    local state pid
    systemctl stop "$service" || return 1
    state=$(systemctl show "$service" --property=ActiveState --value) || return 1
    pid=$(systemctl show "$service" --property=MainPID --value) || return 1
    [[ $pid == 0 && ( $state == inactive || $state == failed ) ]]
}

start_service() {
    systemctl start "$service" || return 1
    for attempt in {1..30}; do
        if systemctl is-active --quiet "$service" && [[ $(curl --silent --max-time 2 --output /dev/null --write-out "%{http_code}" "$health_url") == 204 ]]; then
            return 0
        fi
        sleep 1
    done
    return 1
}

new_generation() {
    local release=$1 path
    (cd -- "$release" && sha256sum --check --status SNAPSHOT.SHA256) || fail "Snapshot checksum mismatch."
    [[ $(sqlite3 -readonly -batch -bail "$release/initial.db3" 'PRAGMA quick_check;') == ok ]] ||
        fail "Snapshot integrity check failed."

    path=$(mktemp -d "$state_root/generations/gen.XXXXXXXX")
    chmod 0755 "$path"
    ln -s -- "$release/app" "$path/app"
    install -d -m 0700 -o "$service_user" -g "$service_group" "$path/data"
    install -m 0600 -o "$service_user" -g "$service_group" "$release/initial.db3" "$path/data/mini-crm.db3"
    printf 'generations/%s\n' "${path##*/}"
}

current=$(read_pointer current)
previous=$(read_pointer previous)
case "$operation" in
    deploy)
        bundle=$(realpath -- "$2")
        version=$3
        valid_release_version "$version" || fail "Invalid release version."
        archive="MiniCrm-$version-web-linux-x64.tar.gz"
        release="$release_root/$version"
        [[ ! -e $release && ! -L $release ]] || fail "Release $version is already installed. Use rollback to reactivate an existing generation."
        release_stage=$(mktemp -d "$release_root/.stage.XXXXXXXX")
        cp -- "$bundle/$archive" "$bundle/manifest.json" "$bundle/SHA256SUMS" "$release_stage/"
        (
            cd -- "$release_stage"
            [[ $(wc -l < SHA256SUMS) == 2 ]]
            grep -Eq "^[[:xdigit:]]{64}  ${archive//./\\.}$" SHA256SUMS
            grep -Eq '^[[:xdigit:]]{64}  manifest\.json$' SHA256SUMS
            sha256sum --check --strict SHA256SUMS
        ) || fail "The package checksums did not validate."
        mkdir -- "$release_stage/tree"
        tar --no-same-owner --no-same-permissions -xzf "$release_stage/$archive" -C "$release_stage/tree"
        test -x "$release_stage/tree/app/MiniCrm.WebApp" || fail "MiniCrm executable missing."
        cmp -s -- "$release_stage/manifest.json" "$release_stage/tree/manifest.json" || fail "The embedded manifest differs."
        chmod -R a+rX,go-w -- "$release_stage/tree"
        mv -T -- "$release_stage/tree" "$release"
        target=$(new_generation "$release")
        ;;
    reset)
        [[ -n $current ]] || fail "No active MiniCrm release."
        app=$(readlink -- "$state_root/$current/app")
        release=${app%/app}
        [[ $(dirname -- "$release") == "$release_root" ]] || fail "Active release is outside the configured releases directory."
        target=$(new_generation "$release")
        ;;
    rollback)
        [[ -n $current && -n $previous && $current != "$previous" ]] || fail "No previous MiniCrm generation."
        target=$previous
        ;;
esac

log "Starting MiniCrm $operation."
stop_service || fail "Service did not stop cleanly. The active database was retained."
point current "$target"

if ! start_service; then
    log "The new generation did not become ready. Recovering the previous state."
    stop_service || fail "Could not stop the failed generation. Retained both database generations for recovery."
    point current "$current"
    if [[ -n $current ]]; then
        start_service || fail "The original generation was restored but did not become ready. Inspect the service journal."
    fi
    if [[ $operation != rollback ]]; then
        rm -rf -- "$state_root/$target"
        if [[ $operation == deploy ]]; then rm -rf -- "$release"; fi
    fi
    fail "MiniCrm $operation failed. The original generation was restored."
fi

case "$operation" in
    deploy|rollback) point previous "$current" ;;
esac

if [[ $operation == deploy && -n $previous && $previous != "$current" ]]; then
    rm -rf -- "$state_root/$previous"
elif [[ $operation == reset && $current != "$previous" ]]; then
    rm -rf -- "$state_root/$current"
fi

log "MiniCrm $operation completed successfully."

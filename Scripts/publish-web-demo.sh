#!/usr/bin/env bash
set -euo pipefail

repo=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd -P)
source "$repo/Scripts/release-version.sh"

if (( $# < 2 || $# > 3 )) || ! valid_release_version "$2"; then
    echo "Usage: $0 (MiniCrm|MiniErp) 7.YY.MMDD.N [publish-root]" >&2
    exit 2
fi

app=$1
case "$app" in
    MiniCrm|MiniErp) ;;
    *) echo "Unsupported web demo: $app" >&2; exit 2 ;;
esac
version=$2
publish_root=${3:-/home/teo/Dev/Tripous.Seven.Publish}
parent="$publish_root/$version/web"
destination="$parent/$app"
project="$repo/Samples/$app/$app.WebApp/$app.WebApp.csproj"
commit=$(git -C "$repo" rev-parse HEAD)
js_commit=$(git -C "$repo/../TripousJS" rev-parse HEAD)
checkout_dirty=false
js_dirty=false
if [[ -n $(git -C "$repo" status --porcelain --untracked-files=normal) ]]; then checkout_dirty=true; fi
if [[ -n $(git -C "$repo/../TripousJS" status --porcelain --untracked-files=normal) ]]; then js_dirty=true; fi

mkdir -p -- "$parent"
if [[ -e "$destination" || -L "$destination" ]]; then
    echo "Release already exists at $destination." >&2
    exit 1
fi

stage=$(mktemp -d "$parent/.$app-stage.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT
mkdir -- "$stage/package" "$stage/artifacts"
package="$stage/package"

dotnet publish "$project" -c Release -r linux-x64 --self-contained true \
    -p:TripousReleaseVersion="$version" -p:PublishSingleFile=false -p:DebugType=None -p:DebugSymbols=false -o "$package/app"
test -x "$package/app/$app.WebApp"
test -s "$package/app/wwwroot/_content/TripousJS/js/tp-WebDesk.js"
test -s "$package/app/wwwroot/images/Tripous.jpg"

cp -R -- "$repo/Scripts/PublicDemo/$app" "$package/deployment"
if [[ $app == MiniErp ]]; then
    sed -e 's/MiniCrm/MiniErp/g' -e 's/minicrm/minierp/g' -e 's/MINICRM/MINIERP/g' \
        -e 's/mini-crm/mini-erp/g' -e 's/7410/7420/g' \
        "$repo/Scripts/PublicDemo/MiniCrm/manage.sh" > "$package/deployment/manage.sh"
    chmod +x -- "$package/deployment/manage.sh"
fi
(
    cd -- "$package/app"
    ASPNETCORE_ENVIRONMENT=Production DOTNET_ENVIRONMENT=Production \
        "./$app.WebApp" --prepare-public-demo-snapshot "$package/initial.db3"
)
if [[ $(sqlite3 -batch -bail "$package/initial.db3" 'PRAGMA journal_mode=DELETE;') != delete ]] ||
   [[ $(sqlite3 -batch -bail "$package/initial.db3" 'PRAGMA quick_check;') != ok ]] ||
   [[ -n $(sqlite3 -batch -bail "$package/initial.db3" 'PRAGMA foreign_key_check;') ]]; then
    echo "The initial SQLite snapshot did not pass validation." >&2
    exit 1
fi
test ! -e "$package/initial.db3-wal"
test ! -e "$package/initial.db3-shm"

archive="$app-$version-web-linux-x64.tar.gz"
cat > "$package/manifest.json" <<JSON
{
  "application": "$app.WebApp",
  "version": "$version",
  "gitCommit": "$commit",
  "checkoutDirty": $checkout_dirty,
  "tripousJsCommit": "$js_commit",
  "tripousJsCheckoutDirty": $js_dirty,
  "configuration": "Release",
  "runtime": "linux-x64",
  "selfContained": true,
  "snapshot": "initial.db3",
  "archive": "$archive"
}
JSON
(cd -- "$package" && sha256sum -- initial.db3 > SNAPSHOT.SHA256)
cp -- "$package/manifest.json" "$stage/artifacts/"
tar -C "$package" -czf "$stage/artifacts/$archive" .
(
    cd -- "$stage/artifacts"
    sha256sum -- "$archive" manifest.json > SHA256SUMS
    sha256sum -c SHA256SUMS
)
mv -T --no-clobber -- "$stage/artifacts" "$destination"
if [[ -d "$stage/artifacts" ]]; then
    echo "Another publish created $destination while this run was building." >&2
    exit 1
fi

echo "$app web demo $version published locally to $destination"

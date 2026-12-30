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
    *) echo "Unsupported desktop app: $app" >&2; exit 2 ;;
esac
version=$2
publish_root=${3:-/home/teo/Dev/Tripous.Seven.Publish}
destination="$publish_root/$version/desktop/$app"
app_dir="$repo/Samples/$app/$app.App"
project="$app_dir/$app.App.csproj"
commit=$(git -C "$repo" rev-parse HEAD)
checkout_status=$(git -C "$repo" status --porcelain --untracked-files=normal)
parent=$(dirname -- "$destination")

mkdir -p -- "$parent"
if [[ -e "$destination" || -L "$destination" ]]; then
    echo "Release already exists at $destination. Use a new version or a separate publish root." >&2
    exit 1
fi

stage=$(mktemp -d "$parent/.$app-stage.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT
mkdir -- "$stage/artifacts"

for rid in linux-x64 win-x64; do
    files="$stage/$rid"
    dotnet publish "$project" -c Release -r "$rid" --self-contained true \
        -p:TripousReleaseVersion="$version" -p:PublishSingleFile=false -p:DebugType=None \
        -p:DebugSymbols=false -o "$files"

    cp -- "$app_dir/DesktopReleaseReadMe.md" "$files/README.md"
    cat > "$files/desktop-demo.json" <<'JSON'
{
  "DesktopDemo": {
    "Enabled": true
  }
}
JSON

    package="$app-$version-$rid"
    if [[ $rid == linux-x64 ]]; then
        test -x "$files/$app.App"
        tar -C "$files" -czf "$stage/artifacts/$package.tar.gz" .
    else
        test -f "$files/$app.App.exe"
        (cd -- "$files" && zip -q -r "$stage/artifacts/$package.zip" .)
    fi
done

checkout_dirty=false
if [[ -n $checkout_status ]]; then
    checkout_dirty=true
fi

(
    cd -- "$stage/artifacts"
    cat > manifest.json <<JSON
{
  "application": "$app",
  "version": "$version",
  "gitCommit": "$commit",
  "checkoutDirty": $checkout_dirty,
  "configuration": "Release",
  "selfContained": true,
  "packages": [
    "$app-$version-linux-x64.tar.gz",
    "$app-$version-win-x64.zip"
  ]
}
JSON
    sha256sum -- "$app-$version-linux-x64.tar.gz" "$app-$version-win-x64.zip" manifest.json > SHA256SUMS
    sha256sum -c SHA256SUMS
)

mv -T --no-clobber -- "$stage/artifacts" "$destination"
if [[ -d "$stage/artifacts" ]]; then
    echo "Another publish created $destination while this run was building." >&2
    exit 1
fi

echo "$app $version published locally to $destination"

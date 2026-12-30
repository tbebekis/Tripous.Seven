#!/usr/bin/env bash
set -euo pipefail

if (( $# > 1 )); then
    echo "Usage: $0 [publish-root]" >&2
    exit 2
fi

scripts=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)
source "$scripts/release-version.sh"
root=${1:-/home/teo/Dev/Tripous.Seven.Publish}
version=$(dotnet msbuild "$scripts/../Tripous/Tripous.csproj" -getProperty:Version)
if ! valid_release_version "$version"; then
    echo "Invalid release version from Directory.Build.props: $version" >&2
    exit 1
fi

mkdir -p -- "$root"
destination="$root/$version"
if [[ -e "$destination" || -L "$destination" ]]; then
    echo "Release already exists at $destination." >&2
    exit 1
fi

stage=$(mktemp -d "$root/.demo-release.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT

for app in MiniCrm MiniErp; do
    "$scripts/publish-desktop.sh" "$app" "$version" "$stage"
    "$scripts/publish-web-demo.sh" "$app" "$version" "$stage"
done

mv -T --no-clobber -- "$stage/$version" "$destination"
if [[ -d "$stage/$version" ]]; then
    echo "Another publish created $destination while this run was building." >&2
    exit 1
fi

echo "Demo release $version published locally to $destination"

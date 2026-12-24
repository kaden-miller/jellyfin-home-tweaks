#!/usr/bin/env bash
# Builds the plugin for Jellyfin 12 and Jellyfin 10.11.
#
#   ./build.sh 1.0.0.0
#
# Output: dist/home-tweaks_<version>_jf12.zip and dist/home-tweaks_<version>_jf10.zip
# Uses a local .NET 10 SDK if there is one, otherwise Docker.
set -euo pipefail

VERSION="${1:-0.0.0.0}"
if ! [[ "$VERSION" =~ ^[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
    echo "Version must look like 1.2.3.0 (four numbers). Got: $VERSION" >&2
    exit 1
fi

cd "$(dirname "$0")"
PROJECT="Jellyfin.Plugin.HomeTweaks/Jellyfin.Plugin.HomeTweaks.csproj"
DLL="Jellyfin.Plugin.HomeTweaks.dll"

if [[ -z "${IN_BUILD_CONTAINER:-}" ]] && ! (command -v dotnet >/dev/null && dotnet --list-sdks | grep -q '^10\.'); then
    echo "No local .NET 10 SDK; building in Docker."
    # The named volume keeps downloaded packages between builds.
    exec docker run --rm -e IN_BUILD_CONTAINER=1 -v "$PWD":/src -w /src \
        -v hometweaks-nuget:/root/.nuget/packages \
        mcr.microsoft.com/dotnet/sdk:10.0 bash -c "apt-get update -qq >/dev/null && apt-get install -y -qq zip >/dev/null && ./build.sh '$VERSION'"
fi

rm -rf dist .build
mkdir -p dist
for target in jf12 jf10; do
    out="dist/build-$target"
    # Separate scratch folders per target, kept outside the project folder: the
    # two builds use different .NET versions and must not see each other's files.
    dotnet publish "$PROJECT" -c Release --nologo -v quiet \
        -nodeReuse:false -p:UseSharedCompilation=false \
        -p:JellyfinTarget="$target" -p:Version="$VERSION" \
        -p:BaseIntermediateOutputPath="$PWD/.build/$target/obj/" \
        -p:BaseOutputPath="$PWD/.build/$target/bin/" \
        -o "$out"
    (cd "$out" && zip -q -X "../home-tweaks_${VERSION}_${target}.zip" "$DLL")
    rm -rf "$out"
done

ls -l dist

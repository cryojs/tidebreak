#!/bin/bash
# Builds the website into Web/dist/tidebreak. Use "./build.sh fast" for a quick (but slower running) test build.
set -euo pipefail
cd "$(dirname "$0")"
export DOTNET_CLI_TELEMETRY_OPTOUT=1

# Get a private copy of .NET with the WebAssembly compiler the first time
if [ ! -e .dotnet/ready ]; then
    echo "Downloading the compiler (first time only)..."
    curl -sSfL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 8.0 --install-dir .dotnet
    DOTNET_ROOT=$PWD/.dotnet .dotnet/dotnet workload install wasm-tools --skip-manifest-update
    touch .dotnet/ready
fi
export DOTNET_ROOT=$PWD/.dotnet

# Make smaller versions of new or changed songs, the originals are too big for free web hosting
encode() {
    out="wwwroot/${1#../}"; out="${out%.mp3}.webm"
    [ "$out" -nt "$1" ] && return
    mkdir -p "$(dirname "$out")"
    ffmpeg -nostdin -v error -y -i "$1" -map 0:a -map_metadata -1 -c:a libopus -b:a 32k -f webm "$out.tmp" && mv "$out.tmp" "$out"
}
export -f encode
find ../Content/Audio/Map ../Content/Audio/Menu -name '*.mp3' -print0 | xargs -0 -P 4 -I{} bash -c 'encode "$1"' _ {}

# Build with at most 6 cores, since each one can use a lot of memory
rm -rf bin/Release/net8.0/publish
options=(-c Release -m:2 -p:BlazorEnableCompression=false)
[ "${1:-}" = fast ] && options+=(-p:FastBuild=true)
nice taskset -c "0-$(( $(nproc) > 6 ? 5 : $(nproc) - 1 ))" .dotnet/dotnet publish "${options[@]}"

# Replace the old site, but keep the link to the Vercel project
mkdir -p dist/tidebreak
find dist/tidebreak -mindepth 1 -maxdepth 1 ! -name .vercel -exec rm -rf {} +
cp -r bin/Release/net8.0/publish/wwwroot/. dist/tidebreak/
# Web hosts compress files themselves, so leave out the compressed copies
find dist/tidebreak \( -name '*.br' -o -name '*.gz' \) -delete
echo "Built Web/dist/tidebreak ($(du -sh --exclude=.vercel dist/tidebreak | cut -f1))"

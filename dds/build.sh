#!/usr/bin/env bash
# Bygger DDS (Apache 2.0) + bridge_dd.cpp til WebAssembly. Kræver emscripten (testet med 3.1.6).
# Brug: dds/build.sh [sti-til-dds-kilde]. Uden sti hentes den fastlåste version.
# Resultatet er tjekket ind i src/Bridge.Web/wwwroot/dds, så kør kun ved opgradering.
set -euo pipefail

VERSION=v3.1.1
HER="$(cd "$(dirname "$0")" && pwd)"
UD="$HER/../src/Bridge.Web/wwwroot/dds"
ARBEJDE="$(mktemp -d)"
trap 'rm -rf "$ARBEJDE"' EXIT

DDS="${1:-}"
if [ -z "$DDS" ]; then
    DDS="$ARBEJDE/dds"
    git clone --quiet --depth 1 --branch "$VERSION" https://github.com/dds-bridge/dds "$DDS"
fi

SRC="$(cd "$DDS/library/src" && pwd)"
FLAG=(-std=c++20 -O3 -fexceptions -I "$SRC")

cd "$ARBEJDE"
while IFS= read -r -d '' fil; do
    navn="${fil#"$SRC"/}"
    em++ "${FLAG[@]}" -c "$fil" -o "${navn//\//_}.o"
done < <(find "$SRC" -name '*.cpp' -print0)
em++ "${FLAG[@]}" -c "$HER/bridge_dd.cpp" -o bridge_dd.o

mkdir -p "$UD"
em++ -O3 -fexceptions ./*.o -o "$UD/bridge_dd.js" \
    -sMODULARIZE=1 -sEXPORT_NAME=BridgeDD -sENVIRONMENT=web,worker,node \
    -sALLOW_MEMORY_GROWTH=1 -sINITIAL_MEMORY=67108864 -sTOTAL_STACK=4194304 \
    -sEXPORTED_FUNCTIONS=_dd_table,_dd_solve,_dd_tricks,_dd_par,_malloc,_free \
    -sEXPORTED_RUNTIME_METHODS=HEAP32,HEAPU32
cp "$DDS/LICENSE" "$UD/LICENSE-DDS.txt"
ls -l "$UD"

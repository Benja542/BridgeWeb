#!/usr/bin/env bash
# Byggekommando i Cloudflare Pages-projektet "bridgegame" (bridgegame.dk):
#   bash tools/byg-cloudflare.sh
# Output-mappe: publish/wwwroot
set -euo pipefail

curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 10.0
export DOTNET_ROOT="$HOME/.dotnet"
"$DOTNET_ROOT/dotnet" publish src/Bridge.Web -c Release -o publish
python3 tools/udgivelse.py publish/wwwroot

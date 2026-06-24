#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
dotnet run --project src/PlayromaMusic.Game/PlayromaMusic.Game.csproj -c Release

#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
python3 scripts/verify-source.py
dotnet restore PlayromaMusic.sln
dotnet build PlayromaMusic.sln -c Release --no-restore
dotnet test tests/PlayromaMusic.Tests/PlayromaMusic.Tests.csproj -c Release --no-build
echo "Playroma Music build and tests succeeded."

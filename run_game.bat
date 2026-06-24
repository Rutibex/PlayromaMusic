@echo off
setlocal
cd /d "%~dp0"
dotnet run --project src\PlayromaMusic.Game\PlayromaMusic.Game.csproj -c Release

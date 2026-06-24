@echo off
setlocal
cd /d "%~dp0"
if not exist artifacts mkdir artifacts

dotnet run --project src\PlayromaMusic.Cli\PlayromaMusic.Cli.csproj -- validate-style-packs || exit /b 1
dotnet run --project src\PlayromaMusic.Cli\PlayromaMusic.Cli.csproj -- compose --seed 424242 --style jrpg-battle-heroic --project artifacts\battle.playroma.json --midi artifacts\battle.mid || exit /b 1
dotnet run --project src\PlayromaMusic.Cli\PlayromaMusic.Cli.csproj -- analyze-reference --midi artifacts\battle.mid --blueprint artifacts\battle.reference.json || exit /b 1
dotnet run --project src\PlayromaMusic.Cli\PlayromaMusic.Cli.csproj -- generate-descendant --blueprint artifacts\battle.reference.json --mode InspiredBy --seed 424243 --out-project artifacts\descendant.playroma.json --out-midi artifacts\descendant.mid || exit /b 1
echo.
echo Playroma Music CLI demo complete. See the artifacts folder.

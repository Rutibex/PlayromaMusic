@echo off
setlocal
cd /d "%~dp0"
python scripts\verify-source.py || exit /b 1
dotnet restore PlayromaMusic.sln || exit /b 1
dotnet build PlayromaMusic.sln -c Release --no-restore || exit /b 1
dotnet test tests\PlayromaMusic.Tests\PlayromaMusic.Tests.csproj -c Release --no-build || exit /b 1
echo.
echo Playroma Music build and tests succeeded.

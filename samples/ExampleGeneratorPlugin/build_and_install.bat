@echo off
setlocal
pushd "%~dp0"
dotnet build -c Release
if errorlevel 1 exit /b 1
set "DEST=%USERPROFILE%\Documents\PlayromaMusic\Plugins"
if not exist "%DEST%" mkdir "%DEST%"
copy /Y "bin\Release\net8.0\ExampleGeneratorPlugin.dll" "%DEST%\"
echo Installed to %DEST%
popd

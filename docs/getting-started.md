# Getting started

## Install the toolchain

Install the .NET 8 SDK and confirm `dotnet --info` reports an 8.x SDK. Clone or download the repository, then run:

```bash
dotnet restore PlayromaMusic.sln
dotnet build PlayromaMusic.sln -c Release
dotnet test tests/PlayromaMusic.Tests/PlayromaMusic.Tests.csproj -c Release --no-build
```

Launch the desktop application with:

```bash
dotnet run --project src/PlayromaMusic.Game/PlayromaMusic.Game.csproj -c Release
```

## Add a SoundFont

Copy a legally licensed `.sf2` bank into `SoundFonts` beside the source tree or `Documents/PlayromaMusic/SoundFonts`. Restart or rescan from the application. General MIDI and GS-compatible banks provide the most predictable instrument mapping, while orchestral or retro banks give the same generated composition a different timbral identity.

## Create a first cue

1. Press `F4`, select `jrpg-battle-heroic`, and apply it.
2. Return to `F1` to inspect the generated form, roles, harmony, and notes.
3. Press `Space` to play.
4. Press `Ctrl+E` to export MIDI or `F9` to render WAV.
5. Save the editable project with `Ctrl+S`.

## Writable folders

The application creates:

```text
Documents/PlayromaMusic/
  Blueprints/
  Corpora/
  Exports/
  Native/
  Plugins/
  ReferenceMidi/
  SoundFonts/
  StylePacks/
```

Built-in styles remain in the repository and application output. User styles and plugins belong in the writable folders above.

## Troubleshooting

No sound usually means no valid SoundFont was found, the selected backend failed, or the operating-system audio device is unavailable. MIDI export does not require audio playback. Run the CLI `list-soundfonts` command and inspect the Studio diagnostics before reporting a playback issue.

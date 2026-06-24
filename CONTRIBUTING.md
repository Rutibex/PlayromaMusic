# Contributing to Playroma Music

Thank you for helping improve Playroma Music.

## Before opening an issue

Search existing issues, reproduce the problem on the current default branch, and include the operating system, .NET SDK version, audio backend, SoundFont details when relevant, and exact steps. Attach the smallest project, MIDI file, style pack, or seed that reproduces the behavior when you are allowed to share it.

## Development setup

```bash
dotnet restore PlayromaMusic.sln
dotnet build PlayromaMusic.sln -c Debug
dotnet test tests/PlayromaMusic.Tests/PlayromaMusic.Tests.csproj -c Debug
python scripts/verify-source.py
```

## Pull requests

Keep changes focused. Add or update tests for deterministic behavior, persistence, MIDI output, style validation, or regressions. Avoid committing SoundFonts, copyrighted MIDI files, generated audio, build output, or secrets. Update documentation and `CHANGELOG.md` when behavior visible to users changes.

C# code follows `.editorconfig`, nullable reference types, implicit usings, and deterministic generation rules. Randomized systems must derive randomness from the supplied project or operation seed rather than process-global state.

## Style-pack contributions

Validate JSON, use inheritance instead of duplicating foundations, provide an original musical concept rather than a named living composer imitation, and include a clear gameplay or musical purpose. Run `validate-style-packs` and add representative deterministic tests for major new families.

By contributing, you agree that your contribution may be distributed under the repository's MIT License.

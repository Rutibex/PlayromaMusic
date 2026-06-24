# Release process

## Prepare

1. Update `VERSION`, `Directory.Build.props`, `BuildInfo.Version`, and `CHANGELOG.md` together.
2. Run `python scripts/verify-source.py`.
3. Run `dotnet restore PlayromaMusic.sln`, `dotnet build PlayromaMusic.sln -c Release`, and the complete test project.
4. Launch the desktop application and smoke-test generation, playback, scrolling, project save/load, MIDI export, reference analysis, and WAV rendering with a licensed SoundFont.
5. Confirm that the source tree contains no SoundFonts, reference MIDI, generated audio, secrets, build output, or private project data.

## Publish

Create an annotated tag such as `v0.1.0`, push it, and create a GitHub Release from the matching `CHANGELOG.md` section. Attach source archives only after verifying their checksum and extracting them into a clean directory. State supported platforms, required .NET version, known limitations, and any project-schema migration notes.

## After release

Verify the release archive, links, license display, issue templates, and CI status from a signed-out browser session. Move completed changelog entries out of `Unreleased` only as part of a versioned release commit.

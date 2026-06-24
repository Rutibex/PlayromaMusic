# Playroma Music

![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4.svg)
![MIDI](https://img.shields.io/badge/output-MIDI%20%7C%20WAV-35a7a0.svg)

**Playroma Music** is an open-source procedural composition workstation and the first module in the wider Playroma procedural-creation system. It combines deterministic song generation, editable musical structure, JSON-authored styles, SoundFont orchestration, MIDI analysis, and export in one desktop application and command-line toolkit.

The initial public release is deliberately broad: it can create conventional songs, mathematical experiments, classic-console cues, PC-game ambience, and a large catalog of scene-specific JRPG music. It is still an early release, so project-file compatibility may evolve before 1.0.

## Highlights

- Deterministic generation from reusable seeds, with selective regeneration and undo/redo.
- Structured form, harmony, rhythm, melody, arrangement, expression, and instrumentation models.
- **102 playable style packs**, including 40 JRPG, 12 retro-console, and 20 general game-score packs.
- Real-time SoundFont playback with managed MeltySynth support and optional FluidSynth.
- General MIDI export, MIDI import, offline WAV rendering, and project persistence.
- SoundFont-wide orchestration, preset profiling, ensemble search, usage coverage, and curation.
- Reference-MIDI analysis that extracts an editable abstract blueprint and generates original descendants.
- Headless CLI, batch generation, plugin contracts, validation, and deterministic tests.
- Independent scrolling in dense workbenches, including Orchestration and Reference MIDI.

## Quick start

### Requirements

- Windows, Linux, or macOS supported by .NET and MonoGame DesktopGL.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
- A `.sf2` SoundFont for audible playback and WAV rendering. No SoundFont is bundled.

### Build and run

Clone the repository with GitHub's **Code** button, open a terminal in the checkout, then run:

```bash
dotnet restore PlayromaMusic.sln
dotnet build PlayromaMusic.sln -c Release
dotnet run --project src/PlayromaMusic.Game/PlayromaMusic.Game.csproj -c Release
```

Windows users can run `build_windows.bat` and then `run_game.bat`. Linux and macOS users can run `./build.sh` followed by `./run_game.sh`.

Place SoundFonts in either:

```text
PlayromaMusic/SoundFonts
Documents/PlayromaMusic/SoundFonts
```

At first launch the application creates its writable data folders under `Documents/PlayromaMusic`. Data from the former development build is copied forward without overwriting newer files.

## Workspaces

| Key | Workspace | Purpose |
|---|---|---|
| `F1` | Composer | Create and edit structured songs. |
| `F2` | Generation Lab | Explore algorithmic generators and parameters. |
| `F3` | Studio | Arrange clips, mix tracks, play, and export. |
| `F4` | Style Packs | Inspect, apply, validate, and hybridize JSON styles. |
| `F5` | Advanced Composition | Inspect global tension, motif, voicing, and extension systems. |
| `F6` | Orchestration | Explore SoundFonts, ensembles, presets, locks, and coverage. |
| `F7` | Reference MIDI | Analyze MIDI files and generate configurable descendants. |

Common shortcuts include `Space` for playback, `Ctrl+S` to save, `Ctrl+O` to load, `Ctrl+E` to export MIDI, `F9` to render WAV, and `Ctrl+Z` / `Ctrl+Y` for history. Scrollable workbenches accept the mouse wheel, scroll-bar controls, Page Up/Down, Home, and End.

## Command line

```bash
# List available styles
dotnet run --project src/PlayromaMusic.Cli -- list-styles

# Generate a JRPG battle cue
dotnet run --project src/PlayromaMusic.Cli -- compose   --style jrpg-battle-heroic --seed 1234   --project artifacts/battle.playroma.json   --midi artifacts/battle.mid

# Analyze a MIDI reference
dotnet run --project src/PlayromaMusic.Cli -- analyze-reference   --midi references/theme.mid   --blueprint artifacts/theme.reference.json

# Generate an original descendant
dotnet run --project src/PlayromaMusic.Cli -- generate-descendant   --blueprint artifacts/theme.reference.json   --mode InspiredBy --seed 9001   --out-project artifacts/descendant.playroma.json   --out-midi artifacts/descendant.mid
```

See the [CLI guide](docs/cli.md) for the full command map.

## Documentation

- [Getting started](docs/getting-started.md)
- [User guide](docs/user-guide.md)
- [Architecture](docs/architecture.md)
- [Style library](docs/style-library.md)
- [Style-pack authoring](docs/style-pack-authoring.md)
- [Orchestration authoring](docs/orchestration-authoring.md)
- [Reference-MIDI blueprints](docs/reference-blueprints.md)
- [Plugin API](docs/plugins.md)
- [CLI guide](docs/cli.md)
- [Roadmap](docs/roadmap.md)
- [Release process](docs/releasing.md)

## Repository layout

```text
src/                 Application, CLI, engine, generators, MIDI, and audio projects
tests/               xUnit regression and determinism tests
StylePacks/           Built-in inherited JSON style catalog
examples/             Example settings and expectation files
samples/              External plugin sample
SoundFonts/           Empty distribution folder for user-supplied banks
Native/               Optional native-runtime notes
docs/                 User and developer documentation
.github/              CI, issue templates, and contribution metadata
```

## Responsible reference use

Reference analysis is intended to learn abstract form, instrumentation, rhythm, harmony, and motif grammar. The generator includes originality checks, but users remain responsible for ensuring they have the right to process source material and distribute generated output. No copyrighted soundtrack files, note sequences, SoundFonts, or sample libraries are included.

## Contributing and license

Bug reports, style packs, documentation improvements, tests, and focused pull requests are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) before submitting changes.

Playroma Music is released under the [MIT License](LICENSE). Third-party dependencies and optional runtimes retain their own licenses; see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

# Architecture

Playroma Music is split into projects with one-way dependencies so musical logic remains usable without the desktop application.

| Project | Responsibility |
|---|---|
| `PlayromaMusic.Core` | Song model, theory, persistence, validation, style/orchestration/reference contracts. |
| `PlayromaMusic.Generators` | Structured, algorithmic, global, orchestration, and descendant generation. |
| `PlayromaMusic.Midi` | Standard MIDI import, export, inspection, and reference analysis. |
| `PlayromaMusic.Audio` | SoundFont discovery, real-time scheduling, synthesis backends, and WAV rendering. |
| `PlayromaMusic.Game` | MonoGame/Gum desktop workstation and workspace interaction. |
| `PlayromaMusic.Cli` | Headless generation, inspection, analysis, batch, and authoring commands. |
| `PlayromaMusic.Tests` | Determinism, persistence, generation, audio, MIDI, and validation regression tests. |

## Deterministic data flow

A master seed is stored in the project. Each subsystem derives stable child seeds for forms, sections, roles, algorithms, candidates, arrangement, orchestration, and descendant generation. Operations record provenance so a failure can be reproduced and a single domain can be regenerated without silently changing unrelated domains.

## Shared song model

All generators produce the same project, song, track, clip, note, controller, tempo, and meter objects. Playback, piano-roll editing, MIDI export, WAV rendering, validation, history, and fingerprinting therefore operate on one representation rather than separate demo pipelines.

## Content boundaries

Built-in JSON styles are embedded in `PlayromaMusic.Generators` and copied to application output for inspection. User styles are loaded afterward and may override matching IDs only when valid. Plugins reference `PlayromaMusic.Core`, keeping the public extension boundary independent of the UI and audio implementations.

## Persistence

Project schema version 8 is stored inside `.playroma.json` documents. Migrations upgrade earlier compatible schemas on load. The public application uses a new extension for clarity, but the serializer is content-driven rather than extension-driven.

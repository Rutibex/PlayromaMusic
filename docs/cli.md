# Command-line interface

Run commands through:

```bash
dotnet run --project src/PlayromaMusic.Cli -- <command> [options]
```

Use `help` to print the authoritative option summary.

## Composition and inspection

- `compose` / `generate`
- `lab-generate`
- `hybrid-compose`
- `inspect-structure`
- `preview`
- `verify`
- `render-wav`

## Catalogs and styles

- `list-styles`
- `list-style-packs`
- `validate-style-packs`
- `list-presets`
- `list-algorithms`
- `list-soundfonts`

## MIDI and batch work

- `import-midi`
- `analyze-midi`
- `batch`
- `script-compose`

## Orchestration

- `new-universe`
- `randomize-project`
- `inspect-orchestration`
- `list-soundfont-presets`
- `profile-soundfont`
- `list-ensembles`
- `list-traits`
- `soundfont-expedition`
- `edit-preset`
- `apply-preset-overrides`
- `export-preset-overrides`
- `set-randomization-locks`

## Reference MIDI

- `analyze-reference`
- `inspect-blueprint`
- `generate-descendant`
- `infinite-radio`
- `analyze-corpus`
- `export-corpus-style`
- `reference-batch`

## Plugins

- `list-plugins`

Every generated artifact should be written beneath a caller-selected output directory. The repository ignores `artifacts`, MIDI, WAV, and project output by default so local generation does not pollute commits.

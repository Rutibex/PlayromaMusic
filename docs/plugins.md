# Plugin API

The extension API is deliberately defined in `PlayromaMusic.Core`, which has no dependency on the application, GUI, MIDI, audio, or generator projects. An external class library therefore references only Core.

## API compatibility

`PluginMetadata.ApiVersion` is currently `1`. The host rejects other API versions with a diagnostic rather than loading them partially.

Each extension must have a public parameterless constructor and implement at least one supported contract.

## Music generator

Implement `IMusicGeneratorPlugin` when the extension produces role events.

- `CanGenerate` receives the requested generator ID, style, role, and percussion status.
- `Generate` receives the immutable generation context and returns notes, controller changes, and diagnostics.
- Event start times are relative to the referenced section.
- Returned events are clamped to valid MIDI and clip ranges by the host composer.
- Use `context.Seed`; do not use a process-global random generator.
- Observe `context.CancellationToken` during expensive generation.
- Do not mutate `context.Project` unless the plugin explicitly documents that behavior.

A style role selects a generator through `generatorId`:

```json
{
  "id": "lead",
  "role": "lead",
  "generatorId": "example.echo-lead"
}
```

## Style provider

Implement `IStylePackSourcePlugin` to return one or more JSON documents. The normal style resolver validates, inherits, merges, quarantines, and reports plugin styles exactly like disk-authored packs.

A style supplied by a plugin may inherit a built-in pack. This is often the smallest extension:

```json
{
  "schemaVersion": 1,
  "id": "my-external-style",
  "name": "My External Style",
  "family": "pop",
  "abstract": false,
  "extends": "pop-modern",
  "roles": [
    { "id": "lead", "generatorId": "my.generator" }
  ]
}
```

## Neural model adapter

Implement `INeuralSequenceModel` for an optional learned model. The host exposes it as a normal generator whose ID is prefixed with `neural:`. Project settings provide the temperature and maximum token budget.

The application does not bundle a model, runtime, network service, or training data. A neural extension is optional and cannot bypass the normal note-range, section, validation, persistence, and playback boundaries.

## Discovery locations

The host scans top-level DLLs in:

```text
<Application directory>\Plugins
<Working directory>\Plugins
Documents\PlayromaMusic\Plugins
```

Additional project-specific paths can be stored in `advancedComposition.extensions.pluginSearchPaths`.

## Diagnostics and failure behavior

- Assembly and type failures are isolated and recorded.
- A failed generator falls back to the built-in role generator unless the project explicitly disables neural fallback.
- Plugin callbacks execute outside the host collection lock.
- Generator calls receive cancellation.
- Duplicate IDs replace the previous implementation deterministically; IDs should therefore be globally namespaced.

## Example

Build and install the included example:

```bat
samples\ExampleGeneratorPlugin\build_and_install.bat
```

Then press `F5`, choose **Reload extension DLLs**, and inspect `example-echo-pop` in the F4 Style-Pack Workbench.

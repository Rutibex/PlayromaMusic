# User guide

## Navigation and global controls

The top selectors switch workspace, project, and context. `F1` through `F7` jump directly to workspaces. `Space` toggles playback. `Ctrl+S`, `Ctrl+O`, and `Ctrl+E` save, load, and export. `Ctrl+Z` and `Ctrl+Y` navigate project history. `F9` performs offline WAV rendering.

Choice menus support mouse wheel, arrow keys, Page Up/Down, Home/End, clickable scroll buttons, track paging, and draggable thumbs. The Orchestration and Reference MIDI workbenches have separate left-control and right-report scroll regions; point at the region you intend to move.

## Composer

The Composer builds a conventional song from a style and seed. Inspect the form, harmonic plan, role definitions, generated clips, and piano roll. Selective regeneration changes one domain while retaining the rest of the project's deterministic provenance.

## Generation Lab

The Lab exposes mathematical, stochastic, graph, cellular, fractal, chaotic, and sequence-based sources. Parameters can be auditioned, randomized, saved as presets, and combined with structured musical constraints.

## Studio

The Studio provides timeline, clip, mixer, transport, SoundFont, backend, MIDI export, and WAV-render controls. A project may use FluidSynth when available or the managed MeltySynth fallback.

## Style Packs

Style packs define musical intent in JSON: forms, scales, harmonic vocabulary, rhythm patterns, roles, instrument selectors, constraints, and scorers. Apply a single style or create a weighted hybrid. Validation failures are shown instead of allowing malformed packs to crash generation.

## Advanced Composition

This workspace exposes song-level systems such as tension planning, long-range motif return, constraint-based voicing, evolutionary arrangement, scripts, plugins, and optional neural adapters.

## Orchestration

The Orchestration workspace creates ensemble plans across the entire active SoundFont catalog. Use modes, exploration strategy, surprise, locks, local randomization, preset tags, favorites, exclusions, family correction, profiling, and coverage reports. Scroll the left panel to reach every control on smaller windows; scroll the right panel to inspect long preset, ensemble, and trait reports.

## Reference MIDI

Put source MIDI files in `Documents/PlayromaMusic/ReferenceMidi`, rescan, and analyze one. Review inferred roles, sections, harmony, motifs, groove, arrangement, and performance. Edit preservation amounts and originality policy, then generate a descendant or an infinite-radio sequence. The blueprint stores abstractions rather than copying the source note stream.

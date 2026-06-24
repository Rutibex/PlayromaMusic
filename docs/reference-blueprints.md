# Reference-MIDI blueprints

A `.reference.json` file is a portable analysis result. It contains abstract musical behavior and compact similarity signatures, not audio samples or a copy of the source MIDI event stream.

## Main sections

- `source` — fingerprint, title, PPQ, track/note/bar counts, primary tempo, and meter.
- `form` — contiguous sections, repeated families, semantic kinds, energy, density, and confidence.
- `harmony` — global/section keys, functional chord events, cadence bars, harmonic rhythm, chromaticism, and confidence.
- `motifs` — interval, duration, contour, scale-degree, occurrence, importance, and confidence data.
- `rhythm` — steps per bar, swing, syncopation, role grooves, fills, and duration vocabulary.
- `arrangement` — section-level role activity, intensity, register, density, and octave doubling.
- `instrumentation` — source track/channel/bank/program metadata and inferred roles.
- `performance` — velocity, duration, timing, articulation, sustain, controllers, and role profiles.
- `tension` — one point per source bar plus climax and resolution statistics.
- `generation` — mode, target style, preservation controls, mutation flags, and originality settings.
- `originalitySignature` — compact tokens used to compare descendants with the source.

## Preservation values

Every preservation value is between `0.0` and `1.0`:

```json
"preservation": {
  "form": 0.85,
  "sectionLengths": 0.80,
  "harmony": 0.55,
  "harmonicRhythm": 0.70,
  "groove": 0.65,
  "motifContour": 0.35,
  "motifRhythm": 0.45,
  "arrangement": 0.80,
  "instrumentation": 0.10,
  "performance": 0.55,
  "tension": 0.80
}
```

A high value preserves the analyzed dimension. It does not copy notes; it raises the probability and scoring preference for matching abstract behavior.

## Originality policies

- `recognizableRemix` — permits substantial recognizable similarity.
- `avoidDirectQuotation` — default balanced protection.
- `novelMelody` — stricter exact-note, interval, and contour limits.
- `novelHarmonyAndMelody` — also restricts chord and rhythm overlap.
- `structureOnly` — retains only large-scale form and dramatic shape.

Threshold fields are ratios from `0.0` to `1.0`. Lower values are stricter. `maximumRepairPasses` controls how many deterministic regeneration passes may alter motifs, grooves, and harmony before the best available candidate is returned.

## Editing safely

- Section `startBar` values must be contiguous and zero-based.
- Every section needs a unique `id` and a length from 1 to 64 bars.
- Track IDs and harmonic-event IDs must be unique.
- MIDI channels are 0–15; programs are 0–127; banks are 0–16383.
- Harmonic scale degrees are 0–6.
- Motif contour values are -1, 0, or 1.
- Groove probability and confidence values must remain between 0 and 1.
- Every `ReferenceBlueprintDimension` must appear in `generation.preservation`.

The F7 workbench performs common role, exclusion, form, preservation, and originality edits and then normalizes section starts automatically.

## Creating a personal style

Analyze several MIDI files with `analyze-corpus`, inspect the resulting blueprints, then use `export-corpus-style`. The output is a normal style pack and can be inherited, mixed, validated, and hot-reloaded like any authored style.

## Instrument preservation policy (0.8.2)

`generation.instrumentationPolicy` controls how analyzed instruments reach a descendant:

- `modeDefault` preserves source programs for Close Variation, Inspired By, and Structural Remix; prefers source families for Infinite Radio; and re-orchestrates Genre Translation and Radical Descendant.
- `preserveSourcePrograms` copies analyzed bank/program assignments to matched generated roles and prevents the ensemble optimizer from replacing them.
- `preferSourceFamilies` keeps the analyzed family, register, and timbral tags as strong ensemble-selection preferences.
- `reorchestrate` allows the orchestration system to choose an unrelated ensemble.

Exact program preservation means MIDI bank/program identity. Audible identity additionally depends on loading the same SoundFont or synthesizer used by the source file.

Older blueprint JSON remains valid. The legacy `replaceInstrumentation` and `useReferenceInstrumentsAsPreferences` properties are interpreted when the new policy is absent.

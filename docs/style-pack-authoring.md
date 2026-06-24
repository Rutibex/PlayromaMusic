# Style-pack authoring


A style pack is a declarative JSON document. It can inherit one base pack with `extends` and compose any number of reusable mixins with `mixins`.

```json
{
  "schemaVersion": 1,
  "id": "my-style",
  "name": "My Style",
  "description": "A short author-facing description.",
  "version": "1.0.0",
  "family": "pop",
  "abstract": false,
  "extends": "core-musical-foundation",
  "mixins": ["mixin-swing-feel"],
  "tempo": { "minimum": 90, "maximum": 120 },
  "meter": { "beatsPerBar": 4, "beatUnit": 4 },
  "candidateCount": 14,
  "scales": ["major", "mixolydian"],
  "forms": {
    "grammarId": "my-form-v1",
    "productions": [["I", "A", "B", "A'", "B'", "O"]],
    "tokens": []
  },
  "harmony": {
    "grammarId": "my-harmony-v1",
    "progressions": {
      "verse": [[0, 5, 3, 4]],
      "chorus": [[0, 4, 5, 3]]
    }
  },
  "rhythms": [
    { "id": "my-hook", "steps": [1, 0, 1, 0, 0, 1, 0, 0] }
  ],
  "roles": [
    {
      "id": "melody",
      "name": "Lead",
      "role": "lead",
      "generatorId": "",
      "generalMidiProgram": 80,
      "rhythmPatternId": "my-hook",
      "minimumPitch": 60,
      "maximumPitch": 88,
      "density": 72
    }
  ],
  "constraints": {
    "maximumMelodicLeap": 12,
    "minimumChordToneRatio": 0.25,
    "requireCadentialFinalTone": true
  },
  "scoring": {
    "chordTone": 28,
    "motifFidelity": 22,
    "syncopation": 4
  }
}
```

## Merge rules

- `extends` resolves first.
- Mixins resolve in listed order.
- The current document resolves last.
- A non-empty `scales` list replaces inherited scales.
- A non-empty form-production list replaces inherited productions.
- Form tokens, rhythm patterns, harmony sections, and roles are merged by key or ID.
- Role fields omitted by a child retain inherited values.
- `generatorId` is optional. An empty value uses the built-in role generator; a plugin ID routes the role through the plugin host.
- Constraint and scoring fields overlay inherited values one property at a time.
- External files with the same ID override embedded definitions.

## Game-score families and scales

The built-in family values now include `game`, `jrpg`, and `retroConsole` in addition to the original families. These values guide the orchestration system ensemble archetype selection and SoundFont preset affinity; the role-level `instrumentSelector` remains the strongest instrument constraint.

Available scale strings include the original diatonic, modal and pentatonic values plus:

- `blues`
- `harmonicMinor`
- `melodicMinor`
- `doubleHarmonic`
- `wholeTone`
- `diminished`
- `hirajoshi`
- `inSen`
- `yo`
- `iwato`

The reusable game foundations begin at `70-game-score-foundation.style.json`. Prefer inheriting one of those foundations when authoring a new gameplay context so loop forms, countermelody/texture roles, orchestration selectors and shared rhythm IDs remain consistent.

## Important value conventions

- MIDI channels are zero-based: channel `9` is General MIDI percussion channel 10.
- General MIDI programs are zero-based: program `0` is Acoustic Grand Piano.
- Harmony scale degrees are zero-based and should normally be `0` through `6`.
- Rhythm steps use `1` for an onset and `0` for a rest.
- Concrete packs require at least one form, scale, and role.
- Abstract packs are intended as foundations or mixins and do not appear as directly playable styles.

## Validation workflow

1. Copy or create the JSON file in `Documents/PlayromaMusic/StylePacks`.
2. Open the **Style Packs** workspace with `F4`.
3. Choose **Reload JSON**.
4. Open the **Validation** page and inspect diagnostics.
5. Apply the pack or combine it with another pack using the hybrid controls.

The CLI equivalent is:

```bat
dotnet run --project src\PlayromaMusic.Cli -- validate-style-packs
dotnet run --project src\PlayromaMusic.Cli -- list-style-packs
```

## the orchestration system instrument selectors

Roles may define an `instrumentSelector` so the same style can resolve against every preset in the active SoundFont instead of always selecting the fallback program.

```json
"instrumentSelector": {
  "families": ["piano", "guitar", "organ", "synthPad"],
  "requiredTags": [],
  "preferredTags": ["warm", "polyphonic", "supportive"],
  "avoidTags": ["sub-bass", "very-bright"],
  "minimumPitch": 36,
  "maximumPitch": 108,
  "minimumAttack": 0.0,
  "maximumAttack": 1.0,
  "minimumSustain": 0.2,
  "maximumSustain": 1.0,
  "minimumBrightness": 0.0,
  "maximumBrightness": 0.8,
  "minimumPercussiveness": 0.0,
  "maximumPercussiveness": 0.75,
  "styleAffinityWeight": 1.0,
  "noveltyWeight": 0.4,
  "randomWeight": 0.25,
  "maximumLayers": 2,
  "allowedStrategies": ["singleInstrument", "layeredUnison", "registerSplit", "sectionSubstitution"]
}
```

Selectors inherit and overlay with the existing pack merge rules. Family and tag lists are merged by the resolver; scalar values are overlaid only when supplied by the child document. See `ORCHESTRATION_AUTHORING.md` for selection, layering, and authoring guidance.

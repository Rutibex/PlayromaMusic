# Orchestration authoring

## Design rule

A style should normally describe what a role must do and sound like rather than demand one exact MIDI program. The fixed `generalMidiProgram` remains a compatibility fallback and a useful initial audition choice.

## Selector fields

`instrumentSelector` supports:

| Field | Meaning |
|---|---|
| `families` | Acceptable `InstrumentFamily` values. Empty means no family restriction. |
| `requiredTags` | Every listed tag must be present. Use sparingly. |
| `preferredTags` | Adds suitability score when present. |
| `avoidTags` | Subtracts suitability score when present. |
| `minimumPitch`, `maximumPitch` | Required overlap with the role and preset suggested range. |
| `minimumAttack`, `maximumAttack` | Accepted normalized attack profile. |
| `minimumSustain`, `maximumSustain` | Accepted normalized sustain profile. |
| `minimumBrightness`, `maximumBrightness` | Accepted normalized brightness profile. |
| `minimumPercussiveness`, `maximumPercussiveness` | Accepted normalized percussiveness profile. |
| `styleAffinityWeight` | Strength of family affinity for the selected style. |
| `noveltyWeight` | Strength of usage-history exploration. |
| `randomWeight` | Reserved stochastic weighting for compatible extensions. |
| `maximumLayers` | Maximum simultaneous orchestration layers for the role. |
| `allowedStrategies` | Permitted distribution and substitution behaviors. |

All normalized profile bounds are in `[0, 1]`.

## Example role

```json
{
  "id": "texture",
  "name": "Evolving Colour",
  "role": "texture",
  "generalMidiProgram": 89,
  "minimumPitch": 36,
  "maximumPitch": 112,
  "density": 34,
  "instrumentSelector": {
    "families": ["synthPad", "ensemble", "strings", "synthEffects", "organ"],
    "preferredTags": ["sustaining", "atmospheric", "warm"],
    "avoidTags": ["sub-bass", "very-bright"],
    "minimumSustain": 0.45,
    "maximumPercussiveness": 0.55,
    "maximumLayers": 3,
    "allowedStrategies": ["singleInstrument", "layeredUnison", "registerSplit", "sectionSubstitution"]
  }
}
```

## Required versus preferred tags

Required tags are a hard filter. An obscure SoundFont may not contain your exact label, so most stylistic guidance should use preferred and avoided tags. Reserve required tags for technical distinctions such as a drum role requiring `percussive`.

## Family breadth

A narrow family list produces consistent orchestration. A broad list increases reuse across unfamiliar banks. Use Surprise and trait tags to create unusual choices instead of hard-coding deliberately bad family matches.

## Layering

Layering is only considered when:

- the global randomization settings permit it;
- the role selector permits more than one layer;
- the ensemble archetype slot permits more than one layer;
- section energy and the candidate search justify the additional density.

Additional layer channels are allocated from unused MIDI channels while preserving channel 10 for drums.

## Manual catalog overrides

Preset corrections are persisted in the project catalog. The Orchestration workbench (`F6`) handles common edits. The CLI handles repeatable edits:

```bat
dotnet run --project src\PlayromaMusic.Cli -- edit-preset ^
  --project song.playroma.json ^
  --key sf-bank:0:40:key ^
  --family Strings ^
  --add-tags warm,organic,melodic ^
  --remove-tags very-bright ^
  --low 55 --high 103 ^
  --favorite true
```

`examples/preset-overrides.example.json` shows the serializable override shape. Apply or export whole curation sets with:

```bat
dotnet run --project src\PlayromaMusic.Cli -- apply-preset-overrides --project song.playroma.json --overrides examples\preset-overrides.example.json
dotnet run --project src\PlayromaMusic.Cli -- export-preset-overrides --project song.playroma.json --only-marked true --json my-overrides.json
```

Overrides are applied to a cloned catalog first, so a missing preset key or invalid file cannot leave a partially edited project in memory.

## Ensemble archetypes

Archetypes specify role slots, required/optional status, layer bounds, and an additional selector. Slot selectors are merged with style-role selectors. When family sets overlap, the intersection is used; otherwise the archetype overlay is used as a controlled fallback.

## Microstyle traits

Traits are small reusable musical tendencies rather than complete genres. They can add preferred/avoided tags, density adjustments, energy, syncopation, or humanization, and may declare requirements, conflicts, family restrictions, and surprise cost.

Keep traits orthogonal and named for one audible idea. This creates more valid combinations than duplicating entire style packs.

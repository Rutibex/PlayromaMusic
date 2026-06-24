using PlayromaMusic.Core.Extensions;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.Randomness;

namespace ExampleGeneratorPlugin;

public sealed class ExampleEchoGenerator : IMusicGeneratorPlugin
{
    public PluginMetadata Metadata { get; } = new(
        "example.echo-lead",
        "Example Echo Lead",
        "1.0.0",
        "Playroma Music SDK sample",
        "Generates a deterministic echoing lead line from each section's harmonic roots.");

    public bool CanGenerate(GeneratorRequest request) =>
        request.GeneratorId.Equals(Metadata.Id, StringComparison.OrdinalIgnoreCase) &&
        request.Role is TrackRole.Lead or TrackRole.CounterMelody;

    public GeneratorResult Generate(GeneratorContext context)
    {
        GeneratorResult result = new();
        long beatTicks = context.TicksPerQuarterNote * 4L / context.BeatUnit;
        long barTicks = beatTicks * context.BeatsPerBar;
        DeterministicRandom random = new(context.Seed);

        foreach (var section in context.Sections)
        {
            long sectionTicks = section.LengthBars * barTicks;
            long stepTicks = Math.Max(1, barTicks / 2);
            int notes = Math.Max(1, (int)Math.Ceiling(sectionTicks / (double)stepTicks));
            for (int index = 0; index < notes; index++)
            {
                long startTick = index * stepTicks;
                int bar = section.StartBar + (int)(startTick / Math.Max(1, barTicks));
                var harmony = context.Harmony.LastOrDefault(item => item.StartBar <= bar) ?? context.Harmony.FirstOrDefault();
                if (harmony is null) continue;
                int[] intervals = [0, 2, 4, 7, 9];
                int scaleStep = harmony.ScaleDegree + intervals[index % intervals.Length];
                int pitch = 60 + scaleStep + (random.Chance(0.25) ? 12 : 0);
                result.Notes.Add(new GeneratedNoteData
                {
                    SectionId = section.Id,
                    StartTick = startTick,
                    DurationTicks = Math.Min(Math.Max(1, (long)(beatTicks * 1.4)), Math.Max(1, sectionTicks - startTick)),
                    Pitch = Math.Clamp(pitch, context.Role.MinimumPitch, context.Role.MaximumPitch),
                    Velocity = Math.Clamp(62 + (int)(section.Energy * 42) + random.NextInt(-4, 5), 1, 127)
                });
            }
        }
        result.Diagnostics.Add($"Generated {result.Notes.Count} notes from plugin seed {context.Seed}.");
        return result;
    }
}

public sealed class ExampleStyleProvider : IStylePackSourcePlugin
{
    public PluginMetadata Metadata { get; } = new(
        "example.style-provider",
        "Example Style Provider",
        "1.0.0",
        "Playroma Music SDK sample",
        "Supplies a JSON style pack directly from an extension assembly.");

    public IEnumerable<StylePackTextSource> GetStylePacks()
    {
        yield return new StylePackTextSource("""
        {
          "schemaVersion": 1,
          "id": "example-echo-pop",
          "name": "Example Echo Pop",
          "description": "An externally supplied style using the sample echo generator for its lead role.",
          "version": "1.0.0",
          "family": "pop",
          "abstract": false,
          "extends": "pop-modern",
          "tempo": { "minimum": 100, "maximum": 118 },
          "roles": [
            {
              "id": "lead",
              "name": "External Echo Lead",
              "role": "lead",
              "generatorId": "example.echo-lead",
              "midiChannel": 0,
              "generalMidiProgram": 81,
              "isPercussion": false,
              "rhythmPatternId": "pop-hook",
              "minimumPitch": 55,
              "maximumPitch": 91,
              "density": 72
            }
          ]
        }
        """, "ExampleGeneratorPlugin/example-echo-pop.style.json");
    }
}

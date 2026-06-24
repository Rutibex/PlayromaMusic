using PlayromaMusic.Generators.Rhythms;

namespace PlayromaMusic.Tests;

public sealed class EuclideanRhythmTests
{
    [Theory]
    [InlineData(3, 8)]
    [InlineData(5, 8)]
    [InlineData(7, 12)]
    [InlineData(11, 16)]
    public void EuclideanPatternContainsRequestedPulseCount(int pulses, int steps)
    {
        IReadOnlyList<bool> pattern = EuclideanRhythm.Generate(pulses, steps);
        Assert.Equal(steps, pattern.Count);
        Assert.Equal(pulses, pattern.Count(value => value));
    }

    [Fact]
    public void RotationMovesPatternWithoutChangingDensity()
    {
        IReadOnlyList<bool> original = EuclideanRhythm.Generate(5, 12, 0);
        IReadOnlyList<bool> rotated = EuclideanRhythm.Generate(5, 12, 3);
        Assert.Equal(original.Count(value => value), rotated.Count(value => value));
        Assert.NotEqual(string.Join(string.Empty, original.Select(value => value ? "1" : "0")),
            string.Join(string.Empty, rotated.Select(value => value ? "1" : "0")));
    }

    [Fact]
    public void PatternLibraryContainsConventionalAndSyncopatedPatterns()
    {
        Assert.Contains("quarters", RhythmPatternLibrary.Ids);
        Assert.Contains("syncopated", RhythmPatternLibrary.Ids);
        Assert.Contains("clave-3-2", RhythmPatternLibrary.Ids);
        Assert.Equal(16, RhythmPatternLibrary.Get("eighths").Count);
    }
}

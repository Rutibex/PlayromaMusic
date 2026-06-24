using PlayromaMusic.Core.GenerationLab;
using PlayromaMusic.Generators.Algorithms;
using PlayromaMusic.Generators.Presets;

namespace PlayromaMusic.Tests;

public sealed class AlgorithmSourceTests
{
    [Fact]
    public void EveryAlgorithmIsDeterministicFiniteAndProducesTwoChannels()
    {
        AlgorithmSourceFactory factory = new();
        foreach (AlgorithmKind algorithm in Enum.GetValues<AlgorithmKind>())
        {
            AlgorithmParameterPreset preset = AlgorithmParameterPresetLibrary.GetDefault(algorithm);
            AlgorithmSeries first = factory.Generate(algorithm, 123456789, 256, preset.Parameters);
            AlgorithmSeries second = factory.Generate(algorithm, 123456789, 256, preset.Parameters);

            Assert.Equal(256, first.Primary.Length);
            Assert.Equal(256, first.Secondary.Length);
            Assert.Equal(first.Primary, second.Primary);
            Assert.Equal(first.Secondary, second.Secondary);
            Assert.All(first.Primary, value => Assert.True(double.IsFinite(value), algorithm + " primary"));
            Assert.All(first.Secondary, value => Assert.True(double.IsFinite(value), algorithm + " secondary"));
        }
    }

    [Fact]
    public void RevisionSeedChangesEveryAlgorithmStream()
    {
        AlgorithmSourceFactory factory = new();
        foreach (AlgorithmKind algorithm in Enum.GetValues<AlgorithmKind>())
        {
            AlgorithmParameterPreset preset = AlgorithmParameterPresetLibrary.GetDefault(algorithm);
            AlgorithmSeries first = factory.Generate(algorithm, 100, 128, preset.Parameters);
            AlgorithmSeries second = factory.Generate(algorithm, 101, 128, preset.Parameters);
            bool differs = !first.Primary.SequenceEqual(second.Primary) || !first.Secondary.SequenceEqual(second.Secondary);
            Assert.True(differs, algorithm + " ignored its deterministic seed.");
        }
    }
}

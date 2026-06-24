using PlayromaMusic.Core.Generation;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.Persistence;
using PlayromaMusic.Core.Randomness;
using PlayromaMusic.Generators.Lab;

namespace PlayromaMusic.Tests;

public sealed class DeterminismTests
{
    private const ulong GoldenSeed = 424242UL;

    [Fact]
    public void StageOneFoundationRemainsDeterministic()
    {
        FoundationSongGenerator generator = new();
        ProjectDocument first = generator.Generate(GoldenSeed);
        ProjectDocument second = generator.Generate(GoldenSeed);

        Assert.Equal(ProjectFingerprint.Compute(first), ProjectFingerprint.Compute(second));
        Assert.Equal("Amber Machine in D Natural Minor", first.Title);
        Assert.Equal(381, first.Song.EnumerateNotes().Count());
    }

    [Fact]
    public void StageTwoLaboratoryIsDeterministic()
    {
        LabGenerationService generator = new();
        ProjectDocument first = generator.CreateProject(GoldenSeed);
        ProjectDocument second = generator.CreateProject(GoldenSeed);
        Assert.Equal(ProjectFingerprint.Compute(first), ProjectFingerprint.Compute(second));
    }

    [Fact]
    public void DifferentSeedsProduceDifferentLaboratoryFingerprints()
    {
        LabGenerationService generator = new();
        Assert.NotEqual(
            ProjectFingerprint.Compute(generator.CreateProject(100)),
            ProjectFingerprint.Compute(generator.CreateProject(101)));
    }

    [Fact]
    public void ComponentSeedDoesNotDependOnRequestOrder()
    {
        ulong leadFirst = SeedDerivation.Derive(GoldenSeed, "track", "lead");
        _ = SeedDerivation.Derive(GoldenSeed, "track", "drums");
        ulong leadSecond = SeedDerivation.Derive(GoldenSeed, "track", "lead");
        Assert.Equal(leadFirst, leadSecond);
    }
}

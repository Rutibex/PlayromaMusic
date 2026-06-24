using System.Text.Json;
using System.Text.Json.Nodes;
using PlayromaMusic.Core;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.Persistence;
using PlayromaMusic.Generators.Lab;
using PlayromaMusic.Generators.Structured;

namespace PlayromaMusic.Tests;

public sealed class ProjectSerializationTests
{
    [Fact]
    public void StructuredProjectRoundTripPreservesFingerprintAndCandidateScores()
    {
        ProjectDocument original = new StructuredCompositionService().CreateProject(424242, "luminous-pop");
        ProjectDocument loaded = ProjectSerializer.FromJson(ProjectSerializer.ToJson(original));

        Assert.Equal(ProjectFingerprint.Compute(original), ProjectFingerprint.Compute(loaded));
        Assert.Equal(original.StructuredComposition.CandidateScores.Count, loaded.StructuredComposition.CandidateScores.Count);
        Assert.Equal(original.StructuredComposition.FormPlan.Count, loaded.StructuredComposition.FormPlan.Count);
    }

    [Fact]
    public void VersionTwoProjectMigratesWithoutDiscardingLaboratory()
    {
        ProjectDocument stageTwo = new LabGenerationService().CreateProject(424242);
        int notes = stageTwo.Song.EnumerateNotes().Count();
        JsonObject root = JsonNode.Parse(ProjectSerializer.ToJson(stageTwo))!.AsObject();
        root["schemaVersion"] = 2;
        root.Remove("structuredComposition");
        string oldJson = root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });

        ProjectDocument migrated = ProjectSerializer.FromJson(oldJson);
        Assert.Equal(BuildInfo.ProjectSchemaVersion, migrated.SchemaVersion);
        Assert.True(migrated.GenerationLab.Enabled);
        Assert.False(migrated.StructuredComposition.Enabled);
        Assert.Equal(notes, migrated.Song.EnumerateNotes().Count());
        Assert.Contains("migrated-stage2", migrated.Tags);
    }
}

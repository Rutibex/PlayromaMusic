using System.Text.Json;
using System.Text.Json.Nodes;
using PlayromaMusic.Core;
using PlayromaMusic.Core.Generation;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.Persistence;
using PlayromaMusic.Generators.Lab;

namespace PlayromaMusic.Tests;

public sealed class SerializationAndHistoryTests
{
    [Fact]
    public void StageTwoJsonRoundTripPreservesFingerprintAndGraph()
    {
        ProjectDocument original = new LabGenerationService().CreateProject(424242);
        ProjectDocument loaded = ProjectSerializer.FromJson(ProjectSerializer.ToJson(original));
        Assert.Equal(ProjectFingerprint.Compute(original), ProjectFingerprint.Compute(loaded));
        Assert.Equal(original.GenerationLab.Voices.Count, loaded.GenerationLab.Voices.Count);
        Assert.Equal(
            original.GenerationLab.Voices[0].Graph.Nodes.Count,
            loaded.GenerationLab.Voices[0].Graph.Nodes.Count);
    }

    [Fact]
    public void VersionOneProjectMigratesWithoutDiscardingMusic()
    {
        ProjectDocument stageOne = new FoundationSongGenerator().Generate(424242);
        int notes = stageOne.Song.EnumerateNotes().Count();
        JsonObject root = JsonNode.Parse(ProjectSerializer.ToJson(stageOne))!.AsObject();
        root["schemaVersion"] = 1;
        root.Remove("generationLab");
        string oldJson = root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });

        ProjectDocument migrated = ProjectSerializer.FromJson(oldJson);
        Assert.Equal(BuildInfo.ProjectSchemaVersion, migrated.SchemaVersion);
        Assert.False(migrated.GenerationLab.Enabled);
        Assert.Equal(notes, migrated.Song.EnumerateNotes().Count());
        Assert.Contains("migrated-stage1", migrated.Tags);
    }

    [Fact]
    public void HistoryCanUndoAndRedoLaboratoryMutation()
    {
        ProjectDocument project = new LabGenerationService().CreateProject(424242);
        ProjectHistory history = new();
        string original = ProjectFingerprint.Compute(project);

        history.Capture(project, "Lock voice");
        project.GenerationLab.Voices[0].Locked = true;
        string changed = ProjectFingerprint.Compute(project);
        Assert.NotEqual(original, changed);

        project = history.Undo(project);
        Assert.Equal(original, ProjectFingerprint.Compute(project));

        project = history.Redo(project);
        Assert.Equal(changed, ProjectFingerprint.Compute(project));
    }
}

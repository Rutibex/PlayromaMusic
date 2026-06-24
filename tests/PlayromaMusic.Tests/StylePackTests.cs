using System.Text.Json;
using System.Text.Json.Nodes;
using PlayromaMusic.Core;
using PlayromaMusic.Core.Persistence;
using PlayromaMusic.Core.StylePacks;
using PlayromaMusic.Generators.Rhythms;
using PlayromaMusic.Generators.Structured;

namespace PlayromaMusic.Tests;

public sealed class StylePackTests
{
    [Fact]
    public void FiveInitialFamiliesResolveAndValidate()
    {
        string[] expected = ["pop-modern", "jazz-after-hours", "dance-neon-floor", "ambient-drifting-light", "algorithmic-recursive-machines"];
        foreach (string id in expected)
        {
            StructuredStyleDefinition style = StructuredStyleLibrary.Get(id);
            Assert.NotEmpty(style.FormProductions);
            Assert.NotEmpty(style.Roles);
            Assert.NotEmpty(style.Scales);
            Assert.NotEmpty(style.EffectiveSourcePackIds);
        }

        Assert.True(StructuredStyleLibrary.StylePacks.Validation.IsValid,
            string.Join("; ", StructuredStyleLibrary.StylePacks.Validation.Diagnostics
                .Where(item => item.Severity == StyleDiagnosticSeverity.Error)
                .Select(item => item.Message)));
    }

    [Fact]
    public void InheritanceRegistersPackRhythmVocabulary()
    {
        StructuredStyleDefinition jazz = StructuredStyleLibrary.Get("jazz-after-hours");
        Assert.Contains("core-musical-foundation", jazz.EffectiveSourcePackIds);
        Assert.Contains("mixin-swing-feel", jazz.EffectiveSourcePackIds);
        Assert.True(RhythmPatternLibrary.Contains("swing-eighths"));
        Assert.True(RhythmPatternLibrary.Contains("charleston"));
    }

    [Fact]
    public void HybridStyleIsDeterministicAndPersistsItsRecipe()
    {
        StructuredCompositionService service = new();
        StyleBlendSettings blend = new()
        {
            Enabled = true,
            PrimaryPackId = "pop-modern",
            SecondaryPackId = "jazz-after-hours",
            SecondaryWeight = 40
        };

        var first = service.CreateHybridProject(424242, blend);
        var second = service.CreateHybridProject(424242, blend);
        Assert.Equal(ProjectFingerprint.Compute(first), ProjectFingerprint.Compute(second));
        Assert.True(first.StructuredComposition.HybridStyle.Enabled);
        Assert.Equal(40, first.StructuredComposition.HybridStyle.SecondaryWeight);
        Assert.Contains("pop-modern", first.StructuredComposition.ResolvedStylePackIds);
        Assert.Contains("jazz-after-hours", first.StructuredComposition.ResolvedStylePackIds);
    }

    [Fact]
    public void InitialFamiliesProduceDistinctMusicalRequests()
    {
        StructuredCompositionService service = new();
        string[] ids = ["pop-modern", "jazz-after-hours", "dance-neon-floor", "ambient-drifting-light", "algorithmic-recursive-machines"];
        var projects = ids.Select(id => service.CreateProject(880055, id)).ToArray();

        string[] signatures = projects.Select(project =>
            $"{project.Song.TempoMap[0].BeatsPerMinute}|{project.Song.MeterMap[0].Numerator}/{project.Song.MeterMap[0].Denominator}|" +
            string.Join(";", project.StructuredComposition.Roles.Select(role => $"{role.GeneralMidiProgram}:{role.RhythmPatternId}:{role.Density}")) + "|" +
            string.Join(" ", project.StructuredComposition.FormPlan.Select(section => section.Symbol))).ToArray();
        Assert.Equal(5, signatures.Distinct().Count());
    }
    [Fact]
    public void VersionFourProjectMigratesToSchemaFiveWithStyleProvenance()
    {
        StructuredCompositionService service = new();
        var stageFour = service.CreateProject(424242, "luminous-pop");
        JsonObject root = JsonNode.Parse(ProjectSerializer.ToJson(stageFour))!.AsObject();
        root["schemaVersion"] = 4;
        root.Remove("engineVersion");
        JsonObject structured = root["structuredComposition"]!.AsObject();
        structured.Remove("hybridStyle");
        structured.Remove("resolvedStylePackIds");

        var migrated = ProjectSerializer.FromJson(root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        Assert.Equal(BuildInfo.ProjectSchemaVersion, migrated.SchemaVersion);
        Assert.Equal("luminous-pop", migrated.StructuredComposition.HybridStyle.PrimaryPackId);
        Assert.Contains("luminous-pop", migrated.StructuredComposition.ResolvedStylePackIds);
        Assert.Contains("migrated-stage4", migrated.Tags);
    }

}

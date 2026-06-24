using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.MusicTheory;
using PlayromaMusic.Core.StylePacks;
using PlayromaMusic.Core.Validation;
using PlayromaMusic.Generators.Structured;

namespace PlayromaMusic.Tests;

public sealed class GameMusicStylePackTests
{
    [Fact]
    public void GameScoreLibraryContainsDeepJrpgRetroAndPcCatalogs()
    {
        var packs = StructuredStyleLibrary.StylePacks.ConcretePacks;

        Assert.True(packs.Count(pack => pack.Family == StyleFamily.Jrpg) >= 40);
        Assert.True(packs.Count(pack => pack.Family == StyleFamily.RetroConsole) >= 12);
        Assert.True(packs.Count(pack => pack.Family == StyleFamily.Game) >= 20);
        Assert.True(packs.Count >= 100);

        string[] required =
        {
            "jrpg-battle-heroic",
            "jrpg-boss-final-transcendent",
            "jrpg-town-pastoral",
            "jrpg-overworld-heroic",
            "jrpg-airship",
            "jrpg-underground",
            "jrpg-volcano",
            "jrpg-ice",
            "jrpg-romance",
            "jrpg-sorrow",
            "retro-8bit-platform",
            "retro-16bit-shmup",
            "game-industrial-fps",
            "game-medieval-dungeon-exploration"
        };

        Assert.All(required, id => Assert.Contains(packs, pack => pack.Id == id));
    }

    [Fact]
    public void ExpandedScaleLibrarySupportsGameAndJrpgLanguages()
    {
        Assert.Equal(new[] { 0, 2, 3, 5, 7, 8, 11 }, ScaleLibrary.Get(ScaleKind.HarmonicMinor).Intervals);
        Assert.Equal(new[] { 0, 2, 4, 6, 8, 10 }, ScaleLibrary.Get(ScaleKind.WholeTone).Intervals);
        Assert.Equal(new[] { 0, 2, 3, 7, 8 }, ScaleLibrary.Get(ScaleKind.Hirajoshi).Intervals);
        Assert.Equal(new[] { 0, 1, 5, 6, 10 }, ScaleLibrary.Get(ScaleKind.Iwato).Intervals);
    }

    [Fact]
    public void RepresentativeGameStylesGenerateValidDistinctSongs()
    {
        string[] styleIds =
        {
            "jrpg-battle-heroic",
            "jrpg-town-night",
            "jrpg-airship",
            "jrpg-sorrow",
            "retro-8bit-boss",
            "retro-16bit-puzzle",
            "game-industrial-fps",
            "game-medieval-dungeon-exploration",
            "game-survival-horror-save-room"
        };

        StructuredCompositionService service = new();
        ProjectDocument[] projects = styleIds
            .Select((style, index) => service.CreateProject((ulong)(44000 + index), style))
            .ToArray();

        Assert.All(projects, project => Assert.True(
            ProjectValidator.Validate(project).IsValid,
            string.Join("; ", ProjectValidator.Validate(project).Errors)));

        string[] signatures = projects.Select(project =>
            $"{project.Song.TempoMap[0].BeatsPerMinute:0.##}|" +
            $"{project.Song.MeterMap[0].Numerator}/{project.Song.MeterMap[0].Denominator}|" +
            string.Join(',', project.StructuredComposition.Roles.Select(role => $"{role.GeneralMidiProgram}:{role.RhythmPatternId}:{role.Density}")) + "|" +
            string.Join(' ', project.StructuredComposition.FormPlan.Select(section => section.Symbol))).ToArray();

        Assert.Equal(styleIds.Length, signatures.Distinct().Count());
    }

    [Fact]
    public void GameStyleRolesCarryPurposeBuiltInstrumentSelectors()
    {
        var combat = StructuredStyleLibrary.Get("jrpg-boss-final-transcendent");
        var dungeon = StructuredStyleLibrary.Get("game-medieval-dungeon-exploration");
        var chip = StructuredStyleLibrary.Get("retro-8bit-platform");

        Assert.Contains(combat.Roles, role => role.Role == TrackRole.Texture && role.InstrumentSelector.MaximumLayers >= 2);
        Assert.Contains(dungeon.Roles, role => role.Role == TrackRole.Chords && role.GeneralMidiProgram == 19);
        Assert.All(chip.Roles.Where(role => role.Role != TrackRole.Drums), role => Assert.True(role.InstrumentSelector.MaximumLayers <= 1));
    }
}

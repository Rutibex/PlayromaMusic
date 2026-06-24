using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.Persistence;
using PlayromaMusic.Core.StructuredComposition;
using PlayromaMusic.Core.Validation;
using PlayromaMusic.Generators.Structured;

namespace PlayromaMusic.Tests;

public sealed class StructuredCompositionTests
{
    [Fact]
    public void SameSeedAndStyleProduceIdenticalStructuredProject()
    {
        StructuredCompositionService service = new();
        ProjectDocument first = service.CreateProject(424242, "luminous-pop");
        ProjectDocument second = service.CreateProject(424242, "luminous-pop");

        Assert.Equal(ProjectFingerprint.Compute(first), ProjectFingerprint.Compute(second));
        Assert.Equal(first.StructuredComposition.FormPlan.Select(section => section.Symbol),
            second.StructuredComposition.FormPlan.Select(section => section.Symbol));
    }

    [Fact]
    public void FormHarmonyMotifAndRolesAreFullyPopulated()
    {
        ProjectDocument project = new StructuredCompositionService().CreateProject(424242, "tonal-laboratory");
        StructuredCompositionDocument composition = project.StructuredComposition;

        Assert.True(composition.Enabled);
        Assert.True(composition.FormPlan.Count >= 6);
        Assert.Equal(composition.FormPlan.Sum(section => section.LengthBars), project.Song.Sections.Sum(section =>
            (int)(section.LengthTicks / (project.Song.TicksPerQuarterNote * 4L))));
        Assert.All(composition.FormPlan, section =>
            Assert.Contains(composition.HarmonyPlan, harmony => harmony.SectionId == section.Id));
        Assert.Contains(composition.HarmonyPlan, harmony => harmony.Cadence == CadenceKind.Authentic);
        Assert.Contains(composition.FormPlan, section => section.MotifTreatment != MotifTransformationKind.Original);
        Assert.NotEmpty(composition.Motifs[0].DegreeOffsets);
        Assert.Equal(5, composition.Roles.Count);
        Assert.Equal(5, project.Song.Tracks.Count);
        Assert.True(ProjectValidator.Validate(project).IsValid);
    }

    [Fact]
    public void CadenceLabelsMatchTheirHarmonicDestinations()
    {
        ProjectDocument project = new StructuredCompositionService().CreateProject(424242, "luminous-pop");
        foreach (FormSectionPlan section in project.StructuredComposition.FormPlan)
        {
            List<HarmonicEventPlan> events = project.StructuredComposition.HarmonyPlan
                .Where(harmony => harmony.SectionId == section.Id)
                .OrderBy(harmony => harmony.StartBar)
                .ToList();
            HarmonicEventPlan final = events[^1];
            switch (final.Cadence)
            {
                case CadenceKind.Authentic:
                    Assert.Equal(0, final.ScaleDegree);
                    if (events.Count > 1) Assert.Equal(4, events[^2].ScaleDegree);
                    break;
                case CadenceKind.Plagal:
                    Assert.Equal(0, final.ScaleDegree);
                    if (events.Count > 1) Assert.Equal(3, events[^2].ScaleDegree);
                    break;
                case CadenceKind.Deceptive:
                    Assert.Equal(5, final.ScaleDegree);
                    if (events.Count > 1) Assert.Equal(4, events[^2].ScaleDegree);
                    break;
                case CadenceKind.Half:
                    Assert.Equal(4, final.ScaleDegree);
                    break;
            }
        }
    }

    [Fact]
    public void MelodyCandidateSelectionKeepsDiagnosticsAndOneWinnerPerPhrase()
    {
        ProjectDocument project = new StructuredCompositionService().CreateProject(991827, "modal-journey");
        List<PhraseCandidateScore> scores = project.StructuredComposition.CandidateScores;

        Assert.NotEmpty(scores);
        Assert.All(scores.Where(score => score.Selected), score => Assert.True(score.PassedHardConstraints));
        Assert.All(scores.GroupBy(score => new { score.SectionId, score.RoleId, score.PhraseIndex }), group =>
            Assert.Single(group.Where(score => score.Selected)));
        Assert.All(scores.Where(score => score.Selected), score => Assert.True(score.TotalScore > -1000));
    }

    [Fact]
    public void RegeneratingOneRolePreservesAllOtherRoleTracks()
    {
        StructuredCompositionService service = new();
        ProjectDocument project = service.CreateProject(424242, "luminous-pop");
        Dictionary<string, string> before = project.Song.Tracks.ToDictionary(
            track => track.SourceVoiceId,
            FingerprintTrack);

        service.RegenerateRole(project, "arpeggio");

        foreach (SongTrack track in project.Song.Tracks)
        {
            if (track.SourceVoiceId == "arpeggio")
            {
                Assert.NotEqual(before[track.SourceVoiceId], FingerprintTrack(track));
            }
            else
            {
                Assert.Equal(before[track.SourceVoiceId], FingerprintTrack(track));
            }
        }
    }

    [Fact]
    public void LockedRoleSurvivesBulkRegeneration()
    {
        StructuredCompositionService service = new();
        ProjectDocument project = service.CreateProject(424242, "luminous-pop");
        CompositionRoleSettings locked = project.StructuredComposition.Roles.First(role => role.Id == "bass");
        locked.Locked = true;
        string before = FingerprintTrack(StructuredCompositionService.GetTrack(project, "bass")!);

        service.RegenerateUnlocked(project);

        Assert.Equal(before, FingerprintTrack(StructuredCompositionService.GetTrack(project, "bass")!));
        Assert.Equal(0, locked.Revision);
        Assert.All(project.StructuredComposition.Roles.Where(role => !role.Locked), role => Assert.Equal(1, role.Revision));
    }

    private static string FingerprintTrack(SongTrack track) => string.Join("|",
        track.GenerationRevision,
        string.Join(";", track.Clips.SelectMany(clip => clip.Notes)
            .OrderBy(note => note.Id)
            .Select(note => $"{note.Id}:{note.Pitch}:{note.StartTick}:{note.DurationTicks}:{note.Velocity}")));
}

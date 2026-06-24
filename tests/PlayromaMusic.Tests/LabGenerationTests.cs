using PlayromaMusic.Core.GenerationLab;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.Validation;
using PlayromaMusic.Generators.Lab;
using PlayromaMusic.Generators.Presets;

namespace PlayromaMusic.Tests;

public sealed class LabGenerationTests
{
    [Fact]
    public void EveryBuiltInPresetGeneratesAValidPlayableProject()
    {
        LabGenerationService generator = new();
        foreach (LabPresetDefinition preset in LabPresetLibrary.All)
        {
            ProjectDocument project = generator.CreateProject(424242, preset.Id);
            ProjectValidationResult validation = ProjectValidator.Validate(project);
            Assert.True(validation.IsValid, preset.Id + ": " + string.Join(Environment.NewLine, validation.Errors));
            Assert.Equal(project.GenerationLab.Voices.Count(voice => voice.Enabled), project.Song.Tracks.Count);
            Assert.True(project.Song.EnumerateNotes().Any(), preset.Id);
            Assert.All(project.Song.Tracks, track => Assert.True(track.NoteCount > 0, track.Name));
        }
    }

    [Fact]
    public void RegeneratingOneVoicePreservesEveryOtherTrack()
    {
        LabGenerationService generator = new();
        ProjectDocument project = generator.CreateProject(424242);
        AlgorithmVoiceDefinition selected = project.GenerationLab.Voices[0];
        Dictionary<string, string> before = project.Song.Tracks.ToDictionary(track => track.SourceVoiceId, TrackSignature);

        generator.RegenerateVoice(project, selected.Id);

        Assert.NotEqual(before[selected.Id], TrackSignature(LabGenerationService.GetTrack(project, selected.Id)!));
        foreach (SongTrack track in project.Song.Tracks.Where(track => track.SourceVoiceId != selected.Id))
        {
            Assert.Equal(before[track.SourceVoiceId], TrackSignature(track));
        }
    }

    [Fact]
    public void BulkRegenerationPreservesLockedVoices()
    {
        LabGenerationService generator = new();
        ProjectDocument project = generator.CreateProject(424242);
        AlgorithmVoiceDefinition locked = project.GenerationLab.Voices[1];
        locked.Locked = true;
        string lockedBefore = TrackSignature(LabGenerationService.GetTrack(project, locked.Id)!);
        int revisionBefore = locked.Revision;

        generator.RegenerateUnlocked(project);

        Assert.Equal(revisionBefore, locked.Revision);
        Assert.Equal(lockedBefore, TrackSignature(LabGenerationService.GetTrack(project, locked.Id)!));
        Assert.All(project.GenerationLab.Voices.Where(voice => !voice.Locked), voice => Assert.Equal(1, voice.Revision));
    }

    private static string TrackSignature(SongTrack track)
    {
        string notes = string.Join("|", track.Clips.SelectMany(clip => clip.Notes)
            .Select(note => $"{note.Pitch},{note.StartTick},{note.DurationTicks},{note.Velocity}"));
        string controls = string.Join("|", track.Clips.SelectMany(clip => clip.ControlChanges)
            .Select(control => $"{control.ControllerNumber},{control.StartTick},{control.Value}"));
        return $"{track.GenerationRevision};{notes};{controls}";
    }
}

using PlayromaMusic.Audio.Scheduling;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Generators.Lab;
using PlayromaMusic.Generators.Structured;

namespace PlayromaMusic.Tests;

public sealed class InteractionTests
{
    [Fact]
    public void ComposerRoleEditsFlowIntoRegeneratedTrack()
    {
        StructuredCompositionService service = new();
        ProjectDocument project = service.CreateProject(424242, "luminous-pop");
        var role = project.StructuredComposition.Roles.First(item => item.Role == TrackRole.Lead);
        role.GeneralMidiProgram = 40;
        role.MidiChannel = 3;
        role.MinimumPitch = 60;
        role.MaximumPitch = 72;
        role.Density = 45;

        service.RegenerateRole(project, role.Id, forceLocked: true);

        SongTrack track = Assert.Single(project.Song.Tracks.Where(item => item.SourceVoiceId == role.Id));
        Assert.Equal(40, track.GeneralMidiProgram);
        Assert.Equal(3, track.MidiChannel);
        Assert.All(track.Clips.SelectMany(clip => clip.Notes), note => Assert.InRange(note.Pitch, 60, 72));
    }

    [Fact]
    public void LabMapperEditsRegenerateOnlySelectedVoice()
    {
        LabGenerationService service = new();
        ProjectDocument project = service.CreateProject(424242, "fractmus-orchestra");
        var selected = project.GenerationLab.Voices[0];
        SongTrack untouchedBefore = project.Song.Tracks[1];
        string untouchedSignature = Signature(untouchedBefore);

        selected.RhythmMapping.StepsPerBeat = 4;
        selected.RhythmMapping.GateThreshold = 0.7;
        selected.RhythmMapping.Swing = 0.2;
        selected.PitchMapping.MinimumMidiPitch = 48;
        selected.PitchMapping.MaximumMidiPitch = 72;
        service.RegenerateVoice(project, selected.Id, forceLocked: true);

        SongTrack changed = Assert.Single(project.Song.Tracks.Where(item => item.SourceVoiceId == selected.Id));
        Assert.All(changed.Clips.SelectMany(clip => clip.Notes), note => Assert.InRange(note.Pitch, 48, 72));
        Assert.Equal(untouchedSignature, Signature(project.Song.Tracks.First(item => item.Id == untouchedBefore.Id)));
    }

    [Fact]
    public void InvalidLabRhythmEditIsRepairedBeforeRegeneration()
    {
        LabGenerationService service = new();
        ProjectDocument project = service.CreateProject(424242, "fractmus-orchestra");
        var selected = project.GenerationLab.Voices.First(item => item.Id == "henon-harmony");

        selected.RhythmMapping.Swing = -0.05;
        selected.RhythmMapping.StepsPerBeat = 0;
        selected.RhythmMapping.MaximumDurationSteps = 0;

        service.RegenerateVoice(project, selected.Id, forceLocked: true);

        Assert.Equal(0.0, selected.RhythmMapping.Swing);
        Assert.Equal(1, selected.RhythmMapping.StepsPerBeat);
        Assert.True(selected.RhythmMapping.MaximumDurationSteps >= selected.RhythmMapping.MinimumDurationSteps);
        Assert.NotNull(LabGenerationService.GetTrack(project, selected.Id));
    }

    [Fact]
    public void ManuallyInsertedNoteAppearsInPlaybackSnapshot()
    {
        ProjectDocument project = new StructuredCompositionService().CreateProject(424242, "luminous-pop");
        SongTrack track = project.Song.Tracks[0];
        SongClip clip = track.Clips[0];
        NoteEvent manual = new()
        {
            Id = "manual-test-note",
            Pitch = 67,
            StartTick = 120,
            DurationTicks = 480,
            Velocity = 91
        };
        clip.Notes.Add(manual);

        SongPlaybackSnapshot snapshot = SongPlaybackSnapshot.Create(project.Song, 44100, 0.5);

        Assert.Contains(snapshot.Events, item =>
            item.Kind == PlaybackEventKind.NoteOn &&
            item.Data1 == manual.Pitch &&
            item.Data2 == manual.Velocity);
    }

    private static string Signature(SongTrack track) => string.Join(
        ";",
        track.Clips.SelectMany(clip => clip.Notes)
            .Select(note => $"{note.Pitch}:{note.StartTick}:{note.DurationTicks}:{note.Velocity}"));
}

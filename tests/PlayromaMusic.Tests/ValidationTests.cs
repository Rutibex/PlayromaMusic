using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.Validation;
using PlayromaMusic.Generators.Lab;

namespace PlayromaMusic.Tests;

public sealed class ValidationTests
{
    [Fact]
    public void GeneratedLaboratoryProjectPassesValidation()
    {
        ProjectDocument project = new LabGenerationService().CreateProject(424242);
        ProjectValidationResult result = ProjectValidator.Validate(project);
        Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Errors));
    }

    [Fact]
    public void InvalidPitchIsRejected()
    {
        ProjectDocument project = new LabGenerationService().CreateProject(424242);
        project.Song.Tracks[0].Clips[0].Notes[0].Pitch = 200;
        Assert.False(ProjectValidator.Validate(project).IsValid);
    }

    [Fact]
    public void BrokenGraphReferenceIsRejected()
    {
        ProjectDocument project = new LabGenerationService().CreateProject(424242);
        project.GenerationLab.Voices[0].Graph.PitchOutputNodeId = "missing-node";
        Assert.False(ProjectValidator.Validate(project).IsValid);
    }

    [Fact]
    public void InvalidControlChangeIsRejected()
    {
        ProjectDocument project = new LabGenerationService().CreateProject(424242);
        SongClip clip = project.Song.Tracks.First(track => track.ControlChangeCount > 0).Clips.First(clip => clip.ControlChanges.Count > 0);
        clip.ControlChanges[0].ControllerNumber = 300;
        Assert.False(ProjectValidator.Validate(project).IsValid);
    }
}

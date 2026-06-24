using PlayromaMusic.Core.Model;
using PlayromaMusic.Generators.Lab;
using PlayromaMusic.Midi;

namespace PlayromaMusic.Tests;

public sealed class MidiExportTests
{
    [Fact]
    public void ExportedLaboratoryMidiContainsSeparateTracksNotesAndControlChanges()
    {
        ProjectDocument project = new LabGenerationService().CreateProject(424242);
        string directory = Path.Combine(Path.GetTempPath(), "PlayromaMusicTests", Guid.NewGuid().ToString("N"));
        string path = Path.Combine(directory, "stage2.mid");

        try
        {
            MidiExportResult export = new MidiExportService().Export(project, path);
            MidiInspectionSummary summary = MidiInspectionService.Inspect(path);

            Assert.True(File.Exists(path));
            Assert.True(summary.IsMultiTrack);
            Assert.Equal(project.Song.Tracks.Count + 1, summary.TrackChunkCount);
            Assert.Equal(project.Song.EnumerateNotes().Count(), summary.NoteCount);
            Assert.Equal(project.Song.EnumerateControlChanges().Count(), summary.ControlChangeCount);
            Assert.True(summary.ControlChangeCount > 0);
            Assert.Equal(project.Song.TicksPerQuarterNote, summary.TicksPerQuarterNote);
            Assert.Equal(summary.TrackChunkCount, export.TrackChunkCount);
            Assert.Equal(summary.ControlChangeCount, export.ControlChangeCount);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}

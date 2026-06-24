using PlayromaMusic.Core.Model;
using PlayromaMusic.Generators.Structured;
using PlayromaMusic.Midi;

namespace PlayromaMusic.Tests;

public sealed class StructuredMidiExportTests
{
    [Fact]
    public void StructuredSongExportsAsConductorPlusFiveRoleTracks()
    {
        ProjectDocument project = new StructuredCompositionService().CreateProject(424242, "luminous-pop");
        string directory = Path.Combine(Path.GetTempPath(), "PlayromaMusicTests", Guid.NewGuid().ToString("N"));
        string path = Path.Combine(directory, "stage3.mid");
        MidiExportResult result = new MidiExportService().Export(project, path);
        MidiInspectionSummary inspected = MidiInspectionService.Inspect(path);

        Assert.Equal(6, result.TrackChunkCount);
        Assert.Equal(6, inspected.TrackChunkCount);
        Assert.True(inspected.IsMultiTrack);
        Assert.True(inspected.NoteCount > 100);
    }
}

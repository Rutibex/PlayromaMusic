using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using PlayromaMusic.Audio.Rendering;
using PlayromaMusic.Audio.Scheduling;
using PlayromaMusic.Audio.SoundFonts;
using PlayromaMusic.Core;
using PlayromaMusic.Core.Audio;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.Persistence;
using PlayromaMusic.Generators.Structured;

namespace PlayromaMusic.Tests;

public sealed class AudioEngineTests
{
    [Fact]
    public void TempoTimelineConvertsAcrossTempoChanges()
    {
        SongDocument song = new()
        {
            TicksPerQuarterNote = 960,
            TempoMap =
            [
                new TempoChange { Tick = 0, BeatsPerMinute = 120 },
                new TempoChange { Tick = 960, BeatsPerMinute = 60 }
            ]
        };

        TempoTimeline timeline = new(song, 44100);

        Assert.Equal(22050, timeline.TickToSample(960));
        Assert.Equal(66150, timeline.TickToSample(1920));
        Assert.Equal(1920, timeline.SampleToTick(66150));
    }

    [Fact]
    public void PlaybackSnapshotOrdersEventsAndIncludesTail()
    {
        ProjectDocument project = new StructuredCompositionService().CreateProject(424242, "luminous-pop");
        SongPlaybackSnapshot snapshot = SongPlaybackSnapshot.Create(project.Song, 44100, 1.25);

        Assert.NotEmpty(snapshot.Events);
        Assert.Equal(project.Song.Tracks.Count, snapshot.Tracks.Count);
        Assert.True(snapshot.TotalLengthSamples > snapshot.MusicalLengthSamples);
        Assert.True(snapshot.Events.Zip(snapshot.Events.Skip(1), (a, b) => a.Sample <= b.Sample).All(value => value));
        Assert.Contains(snapshot.Events, item => item.Kind == PlaybackEventKind.NoteOn);
        Assert.Contains(snapshot.Events, item => item.Kind == PlaybackEventKind.NoteOff);
    }

    [Fact]
    public void SoundFontManagerRecognizesRiffSfbkHeader()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            string soundFont = Path.Combine(directory, "test-bank.sf2");
            byte[] header = new byte[12];
            Encoding.ASCII.GetBytes("RIFF").CopyTo(header, 0);
            Encoding.ASCII.GetBytes("sfbk").CopyTo(header, 8);
            File.WriteAllBytes(soundFont, header);

            SoundFontManager manager = new([directory]);
            IReadOnlyList<SoundFontDescriptor> results = manager.Scan();

            SoundFontDescriptor descriptor = Assert.Single(results);
            Assert.True(descriptor.HeaderValid);
            Assert.Equal(SoundFontFormat.Sf2, descriptor.Format);
            Assert.Equal(Path.GetFullPath(soundFont), descriptor.FullPath);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void WaveWriterCreatesStandardPcmHeader()
    {
        string directory = CreateTemporaryDirectory();
        string path = Path.Combine(directory, "tiny.wav");
        try
        {
            using (WaveFileWriter writer = new(path, 44100))
            {
                writer.Write(new byte[16]);
            }

            byte[] data = File.ReadAllBytes(path);
            Assert.Equal("RIFF", Encoding.ASCII.GetString(data, 0, 4));
            Assert.Equal("WAVE", Encoding.ASCII.GetString(data, 8, 4));
            Assert.Equal("fmt ", Encoding.ASCII.GetString(data, 12, 4));
            Assert.Equal("data", Encoding.ASCII.GetString(data, 36, 4));
            Assert.Equal(16, BitConverter.ToInt32(data, 40));
            Assert.Equal(60, data.Length);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void StageFourRoundTripPreservesAudioAndMixerSettings()
    {
        ProjectDocument original = new StructuredCompositionService().CreateProject(424242, "modal-journey");
        original.Audio.PreferredBackend = SynthBackendPreference.MeltySynth;
        original.Audio.SoundFontPath = Path.Combine("SoundFonts", "example.sf2");
        original.Audio.MasterVolume = 0.61;
        original.Audio.LoopEnabled = true;
        original.Song.Tracks[0].Muted = true;
        original.Song.Tracks[1].Solo = true;
        original.Song.Tracks[2].Volume = 0.72;
        original.Song.Tracks[2].Pan = -0.35;

        ProjectDocument loaded = ProjectSerializer.FromJson(ProjectSerializer.ToJson(original));

        Assert.Equal(BuildInfo.ProjectSchemaVersion, loaded.SchemaVersion);
        Assert.Equal(ProjectFingerprint.Compute(original), ProjectFingerprint.Compute(loaded));
        Assert.Equal(SynthBackendPreference.MeltySynth, loaded.Audio.PreferredBackend);
        Assert.Equal(0.61, loaded.Audio.MasterVolume, 3);
        Assert.True(loaded.Audio.LoopEnabled);
        Assert.True(loaded.Song.Tracks[0].Muted);
        Assert.True(loaded.Song.Tracks[1].Solo);
        Assert.Equal(0.72, loaded.Song.Tracks[2].Volume, 3);
        Assert.Equal(-0.35, loaded.Song.Tracks[2].Pan, 3);
    }

    [Fact]
    public void VersionThreeProjectMigratesAudioAndMixerDefaults()
    {
        ProjectDocument stageThree = new StructuredCompositionService().CreateProject(424242, "luminous-pop");
        JsonObject root = JsonNode.Parse(ProjectSerializer.ToJson(stageThree))!.AsObject();
        root["schemaVersion"] = 3;
        root.Remove("audio");
        foreach (JsonNode? trackNode in root["song"]!["tracks"]!.AsArray())
        {
            JsonObject track = trackNode!.AsObject();
            track.Remove("muted");
            track.Remove("solo");
            track.Remove("volume");
            track.Remove("pan");
        }

        ProjectDocument migrated = ProjectSerializer.FromJson(root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

        Assert.Equal(BuildInfo.ProjectSchemaVersion, migrated.SchemaVersion);
        Assert.NotNull(migrated.Audio);
        Assert.All(migrated.Song.Tracks, track => Assert.Equal(1.0, track.Volume, 3));
        Assert.Contains("migrated-stage3", migrated.Tags);
    }

    private static string CreateTemporaryDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "PlayromaMusicTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}

using PlayromaMusic.Core.MusicTheory;

namespace PlayromaMusic.Tests;

public sealed class MusicTheoryTests
{
    [Fact]
    public void MiddleCUsesScientificPitchNotation()
    {
        int pitch = ScaleLibrary.Get(ScaleKind.Major).MidiPitchForDegree(PitchClass.C, 0, 4);
        Assert.Equal(60, pitch);
        Assert.Equal("C4", PitchClassUtilities.GetMidiNoteName(pitch));
    }

    [Fact]
    public void CMajorTriadIsCorrect()
    {
        ChordDefinition chord = ChordBuilder.BuildDiatonic(PitchClass.C, ScaleLibrary.Get(ScaleKind.Major), 0, 4);
        Assert.Equal(new[] { 60, 64, 67 }, chord.MidiPitches);
    }

    [Fact]
    public void ScaleDegreeWrapsAcrossOctaves()
    {
        ScaleDefinition scale = ScaleLibrary.Get(ScaleKind.Major);
        Assert.Equal(72, scale.MidiPitchForDegree(PitchClass.C, 7, 4));
        Assert.Equal(59, scale.MidiPitchForDegree(PitchClass.C, -1, 4));
    }
}

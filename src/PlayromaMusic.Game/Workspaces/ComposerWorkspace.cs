using Gum.Forms;
using Gum.Forms.Controls;
using Microsoft.Xna.Framework;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.StructuredComposition;
using PlayromaMusic.Game.Ui;
using PlayromaMusic.Generators.Rhythms;
using PlayromaMusic.Generators.Structured;

namespace PlayromaMusic.Game.Workspaces;

/// <summary>
/// Compact paged structured-composer editor. Exact-size custom buttons prevent
/// Gum theme minimum sizes from colliding with labels and fields.
/// </summary>
internal sealed class ComposerWorkspace
{
    private enum InspectorPage
    {
        RoleAndSound,
        Generation,
        CandidateSummary
    }

    private readonly Action _toggleEnabled;
    private readonly Action _toggleLocked;
    private readonly Action _regenerate;
    private readonly Action _audition;
    private readonly Action<int> _setProgram;
    private readonly Action<int> _setChannel;
    private readonly Action<int> _setMinimumPitch;
    private readonly Action<int> _setMaximumPitch;
    private readonly Action<string> _setRhythm;
    private readonly Action<int> _setDensity;
    private readonly Action<int> _setCandidateCount;
    private readonly Action<int> _setPhraseBars;
    private readonly Action _regenerateMotif;
    private readonly Action _regenerateForm;

    private readonly List<FrameworkElement> _allControls = new();
    private readonly List<FrameworkElement> _soundControls = new();
    private readonly List<FrameworkElement> _generationControls = new();
    private readonly List<FrameworkElement> _candidateControls = new();

    private readonly Label _pageLabel = new() { Text = "Inspector page" };
    private readonly ChoiceField _pageField;
    private readonly Label _summaryLabel = new() { Text = "Role" };

    private readonly Label _programLabel = new() { Text = "General MIDI instrument" };
    private readonly ChoiceField _programField;
    private readonly Label _channelLabel = new() { Text = "MIDI channel" };
    private readonly ChoiceField _channelField;
    private readonly Label _minimumPitchLabel = new() { Text = "Lowest pitch" };
    private readonly ChoiceField _minimumPitchField;
    private readonly Label _maximumPitchLabel = new() { Text = "Highest pitch" };
    private readonly ChoiceField _maximumPitchField;
    private readonly Label _rhythmLabel = new() { Text = "Rhythm pattern" };
    private readonly ChoiceField _rhythmField;

    private readonly Label _densityLabel = new() { Text = "Role density" };
    private readonly ChoiceField _densityField;
    private readonly Label _candidateCountLabel = new() { Text = "Candidates per phrase" };
    private readonly ChoiceField _candidateCountField;
    private readonly Label _phraseBarsLabel = new() { Text = "Bars per phrase" };
    private readonly ChoiceField _phraseBarsField;
    private readonly Label _generationHint = new()
    {
        Text = "Settings regenerate only the affected material. Auto audition can play each accepted result."
    };

    private readonly Label _candidatePhraseLabel = new() { Text = "Selected phrase candidate" };
    private readonly ChoiceField _candidatePhraseField;
    private readonly Label _candidateDetailsLabel = new() { Text = "No candidate data." };
    private readonly Label _candidateHintLabel = new()
    {
        Text = "Choose any phrase from the menu. Only one score card is shown at a time so the page always fits."
    };

    private Rectangle _enabledBounds;
    private Rectangle _lockedBounds;
    private Rectangle _regenerateBounds;
    private Rectangle _auditionBounds;
    private Rectangle _newMotifBounds;
    private Rectangle _newFormBounds;
    private string _enabledText = "Disable";
    private string _lockedText = "Lock";
    private bool _auditionEnabled;

    private readonly string[] _rhythmIds = RhythmPatternLibrary.Ids.OrderBy(id => id, StringComparer.Ordinal).ToArray();
    private PhraseCandidateScore[] _candidateScores = Array.Empty<PhraseCandidateScore>();
    private string _candidateRoleName = string.Empty;
    private int _generatedCandidateCount;
    private string _candidateSignature = string.Empty;
    private bool _visible;

    public ComposerWorkspace(
        ChoiceMenuController choices,
        Action toggleEnabled,
        Action toggleLocked,
        Action regenerate,
        Action audition,
        Action<int> setProgram,
        Action<int> setChannel,
        Action<int> setMinimumPitch,
        Action<int> setMaximumPitch,
        Action<string> setRhythm,
        Action<int> setDensity,
        Action<int> setCandidateCount,
        Action<int> setPhraseBars,
        Action regenerateMotif,
        Action regenerateForm)
    {
        _toggleEnabled = toggleEnabled;
        _toggleLocked = toggleLocked;
        _regenerate = regenerate;
        _audition = audition;
        _setProgram = setProgram;
        _setChannel = setChannel;
        _setMinimumPitch = setMinimumPitch;
        _setMaximumPitch = setMaximumPitch;
        _setRhythm = setRhythm;
        _setDensity = setDensity;
        _setCandidateCount = setCandidateCount;
        _setPhraseBars = setPhraseBars;
        _regenerateMotif = regenerateMotif;
        _regenerateForm = regenerateForm;

        _pageField = choices.Create("composer.page", _ => ApplyPageVisibility(), 6);
        _programField = choices.Create("composer.program", index => _setProgram(index), 14);
        _channelField = choices.Create("composer.channel", index => _setChannel(index), 12);
        _minimumPitchField = choices.Create("composer.minimumPitch", index => _setMinimumPitch(index), 14);
        _maximumPitchField = choices.Create("composer.maximumPitch", index => _setMaximumPitch(index), 14);
        _rhythmField = choices.Create("composer.rhythm", index =>
        {
            if (index >= 0 && index < _rhythmIds.Length) _setRhythm(_rhythmIds[index]);
        }, 12);
        _densityField = choices.Create("composer.density", index => _setDensity((index + 1) * 5), 12);
        _candidateCountField = choices.Create("composer.candidates", index => _setCandidateCount((index + 1) * 2), 12);
        _phraseBarsField = choices.Create("composer.phraseBars", index => _setPhraseBars(index + 1), 8);
        _candidatePhraseField = choices.Create("composer.candidatePhrase", _ => RefreshCandidateDetails(), 12);

        _pageField.SetItems(["Role and instrument", "Phrase generation", "Candidate summary"]);
        _pageField.SetSelectedIndexSilently(0);
        _programField.SetItems(GeneralMidiProgramNames.Select((name, index) => $"{index + 1:000}  {name}"));
        _channelField.SetItems(Enumerable.Range(0, 16).Select(channel => channel == 9 ? "Channel 10  Percussion" : $"Channel {channel + 1}"));
        string[] pitches = Enumerable.Range(0, 128).Select(MidiPitchDisplayName).ToArray();
        _minimumPitchField.SetItems(pitches);
        _maximumPitchField.SetItems(pitches);
        _rhythmField.SetItems(_rhythmIds.Select(Humanize));
        _densityField.SetItems(Enumerable.Range(1, 20).Select(index => $"{index * 5}%"));
        _candidateCountField.SetItems(Enumerable.Range(1, 16).Select(index => (index * 2).ToString()));
        _phraseBarsField.SetItems(Enumerable.Range(1, 8).Select(bars => bars == 1 ? "1 bar" : $"{bars} bars"));
        _candidatePhraseField.SetItems(["No candidate data"]);
        _candidatePhraseField.IsEnabled = false;

        AddAlways(_pageLabel);
        AddAlways(_summaryLabel);

        AddPage(_programLabel, _soundControls);
        AddPage(_channelLabel, _soundControls);
        AddPage(_minimumPitchLabel, _soundControls);
        AddPage(_maximumPitchLabel, _soundControls);
        AddPage(_rhythmLabel, _soundControls);

        AddPage(_densityLabel, _generationControls);
        AddPage(_candidateCountLabel, _generationControls);
        AddPage(_phraseBarsLabel, _generationControls);
        AddPage(_generationHint, _generationControls);

        AddPage(_candidatePhraseLabel, _candidateControls);
        AddPage(_candidateDetailsLabel, _candidateControls);
        AddPage(_candidateHintLabel, _candidateControls);

        SetVisible(false);
    }

    public IEnumerable<UiButton> BuildButtons()
    {
        if (!_visible)
        {
            yield break;
        }

        yield return new UiButton { Label = _enabledText, Bounds = _enabledBounds, Click = _toggleEnabled };
        yield return new UiButton { Label = _lockedText, Bounds = _lockedBounds, Click = _toggleLocked };
        yield return new UiButton { Label = "Regenerate", Bounds = _regenerateBounds, Click = _regenerate };
        yield return new UiButton { Label = "Audition", Bounds = _auditionBounds, Click = _audition, Enabled = () => _auditionEnabled };

        if ((InspectorPage)Math.Clamp(_pageField.SelectedIndex, 0, 2) == InspectorPage.Generation)
        {
            yield return new UiButton { Label = "New motif", Bounds = _newMotifBounds, Click = _regenerateMotif };
            yield return new UiButton { Label = "New form + harmony", Bounds = _newFormBounds, Click = _regenerateForm };
        }
    }

    public void SetVisible(bool visible)
    {
        _visible = visible;
        ApplyPageVisibility();
    }

    public void Relayout(int width, int height)
    {
        if (!_visible) return;

        int x = Math.Max(960, width - 362) + 12;
        const int contentWidth = 326;
        Position(_pageLabel, x, 174, contentWidth, 17);
        _pageField.Bounds = new Rectangle(x, 193, contentWidth, 27);
        Position(_summaryLabel, x, 226, contentWidth, 34);

        const int buttonGap = 4;
        int buttonWidth = (contentWidth - (buttonGap * 3)) / 4;
        int actionY = 266;
        _enabledBounds = new Rectangle(x, actionY, buttonWidth, 26);
        _lockedBounds = new Rectangle(x + buttonWidth + buttonGap, actionY, buttonWidth, 26);
        _regenerateBounds = new Rectangle(x + ((buttonWidth + buttonGap) * 2), actionY, buttonWidth, 26);
        _auditionBounds = new Rectangle(x + ((buttonWidth + buttonGap) * 3), actionY, contentWidth - ((buttonWidth + buttonGap) * 3), 26);

        const int labelHeight = 17;
        const int fieldHeight = 27;
        int y = 304;
        LayoutField(_programLabel, _programField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_channelLabel, _channelField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_minimumPitchLabel, _minimumPitchField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_maximumPitchLabel, _maximumPitchField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_rhythmLabel, _rhythmField, ref y, x, contentWidth, labelHeight, fieldHeight);

        y = 304;
        LayoutField(_densityLabel, _densityField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_candidateCountLabel, _candidateCountField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_phraseBarsLabel, _phraseBarsField, ref y, x, contentWidth, labelHeight, fieldHeight);
        _newMotifBounds = new Rectangle(x, y, contentWidth, 26);
        y += 32;
        _newFormBounds = new Rectangle(x, y, contentWidth, 26);
        y += 35;
        Position(_generationHint, x, y, contentWidth, Math.Max(48, height - y - 42));

        y = 304;
        Position(_candidatePhraseLabel, x, y, contentWidth, labelHeight);
        y += labelHeight + 2;
        _candidatePhraseField.Bounds = new Rectangle(x, y, contentWidth, fieldHeight);
        y += fieldHeight + 12;
        Position(_candidateDetailsLabel, x, y, contentWidth, 144);
        y += 152;
        Position(_candidateHintLabel, x, y, contentWidth, Math.Max(45, height - y - 42));
    }

    public void Update(ProjectDocument project, int selectedRoleIndex)
    {
        if (!_visible || project.StructuredComposition.Roles.Count == 0) return;

        int index = Math.Clamp(selectedRoleIndex, 0, project.StructuredComposition.Roles.Count - 1);
        CompositionRoleSettings role = project.StructuredComposition.Roles[index];
        SongTrack? track = StructuredCompositionService.GetTrack(project, role.Id);

        _summaryLabel.Text =
            $"{role.Name}  |  {(role.Enabled ? "Enabled" : "Disabled")}  |  {(role.Locked ? "Locked" : "Open")}\n" +
            $"{role.Role}  |  {track?.NoteCount ?? 0} notes  |  revision {role.Revision}";
        _enabledText = role.Enabled ? "Disable" : "Enable";
        _lockedText = role.Locked ? "Unlock" : "Lock";
        _auditionEnabled = track is not null;
        _programField.SetSelectedIndexSilently(Math.Clamp(role.GeneralMidiProgram, 0, 127));
        _channelField.SetSelectedIndexSilently(Math.Clamp(role.MidiChannel, 0, 15));
        _minimumPitchField.SetSelectedIndexSilently(Math.Clamp(role.MinimumPitch, 0, 127));
        _maximumPitchField.SetSelectedIndexSilently(Math.Clamp(role.MaximumPitch, 0, 127));
        _rhythmField.SetSelectedIndexSilently(Math.Max(0, Array.FindIndex(_rhythmIds, id => string.Equals(id, role.RhythmPatternId, StringComparison.OrdinalIgnoreCase))));
        _densityField.SetSelectedIndexSilently(Math.Clamp((int)Math.Round(role.Density / 5.0) - 1, 0, 19));
        _candidateCountField.SetSelectedIndexSilently(Math.Clamp((project.StructuredComposition.CandidateCount / 2) - 1, 0, 15));
        _phraseBarsField.SetSelectedIndexSilently(Math.Clamp(project.StructuredComposition.BarsPerPhrase - 1, 0, 7));
        RefreshCandidateData(project, role);
        ApplyPageVisibility();
    }

    private void RefreshCandidateData(ProjectDocument project, CompositionRoleSettings role)
    {
        PhraseCandidateScore[] next = project.StructuredComposition.CandidateScores
            .Where(score => score.Selected && string.Equals(score.RoleId, role.Id, StringComparison.Ordinal))
            .OrderBy(score => score.PhraseIndex)
            .Take(64)
            .ToArray();
        string signature = $"{role.Id}|{role.Revision}|{string.Join(";", next.Select(score => $"{score.Id}:{score.TotalScore:0.000}"))}";
        _candidateRoleName = role.Name;
        _generatedCandidateCount = project.StructuredComposition.CandidateCount;

        if (!string.Equals(signature, _candidateSignature, StringComparison.Ordinal))
        {
            int previousIndex = Math.Max(0, _candidatePhraseField.SelectedIndex);
            _candidateSignature = signature;
            _candidateScores = next;
            if (next.Length == 0)
            {
                _candidatePhraseField.SetItems(["No candidate data"]);
                _candidatePhraseField.SetSelectedIndexSilently(0);
                _candidatePhraseField.IsEnabled = false;
            }
            else
            {
                _candidatePhraseField.SetItems(next.Select(score => $"Phrase {score.PhraseIndex + 1}  -  score {score.TotalScore:0.0}"));
                _candidatePhraseField.SetSelectedIndexSilently(Math.Clamp(previousIndex, 0, next.Length - 1));
                _candidatePhraseField.IsEnabled = true;
            }
        }

        RefreshCandidateDetails();
    }

    private void RefreshCandidateDetails()
    {
        if (_candidateScores.Length == 0)
        {
            _candidateDetailsLabel.Text =
                "No scored phrase candidates are stored for this role.\n\n" +
                "Melody roles usually expose the richest candidate data.";
            return;
        }

        PhraseCandidateScore score = _candidateScores[Math.Clamp(_candidatePhraseField.SelectedIndex, 0, _candidateScores.Length - 1)];
        _candidateDetailsLabel.Text =
            $"{_candidateRoleName} - phrase {score.PhraseIndex + 1}  |  {_generatedCandidateCount} generated\n\n" +
            $"Total               {score.TotalScore,6:0.0}\n" +
            $"Chord {score.ChordToneScore,6:0.0}    Motif {score.MotifFidelityScore,6:0.0}\n" +
            $"Steps {score.StepwiseMotionScore,6:0.0}    Closure {score.PhraseClosureScore,6:0.0}\n" +
            $"Rhythm {score.RhythmBalanceScore,5:0.0}    Range {score.RangeScore,6:0.0}\n" +
            $"Leap penalty        {score.LeapPenalty,6:0.0}";
    }

    private void ApplyPageVisibility()
    {
        foreach (FrameworkElement control in _allControls) control.Visual.Visible = _visible;
        InspectorPage page = (InspectorPage)Math.Clamp(_pageField.SelectedIndex, 0, 2);
        SetPageVisible(_soundControls, _visible && page == InspectorPage.RoleAndSound);
        SetPageVisible(_generationControls, _visible && page == InspectorPage.Generation);
        SetPageVisible(_candidateControls, _visible && page == InspectorPage.CandidateSummary);

        _pageField.Visible = _visible;
        _programField.Visible = _visible && page == InspectorPage.RoleAndSound;
        _channelField.Visible = _programField.Visible;
        _minimumPitchField.Visible = _programField.Visible;
        _maximumPitchField.Visible = _programField.Visible;
        _rhythmField.Visible = _programField.Visible;
        _densityField.Visible = _visible && page == InspectorPage.Generation;
        _candidateCountField.Visible = _densityField.Visible;
        _phraseBarsField.Visible = _densityField.Visible;
        _candidatePhraseField.Visible = _visible && page == InspectorPage.CandidateSummary;
    }

    private void AddAlways(FrameworkElement control)
    {
        control.AddToRoot();
        _allControls.Add(control);
    }

    private void AddPage(FrameworkElement control, List<FrameworkElement> page)
    {
        control.AddToRoot();
        _allControls.Add(control);
        page.Add(control);
    }

    private static void SetPageVisible(IEnumerable<FrameworkElement> controls, bool visible)
    {
        foreach (FrameworkElement control in controls) control.Visual.Visible = visible;
    }

    private static void Position(FrameworkElement control, float x, float y, float width, float height)
    {
        control.X = x;
        control.Y = y;
        control.Width = width;
        control.Height = height;
    }

    private static void LayoutField(Label label, ChoiceField field, ref int y, int x, int width, int labelHeight, int fieldHeight)
    {
        Position(label, x, y, width, labelHeight);
        y += labelHeight + 2;
        field.Bounds = new Rectangle(x, y, width, fieldHeight);
        y += fieldHeight + 7;
    }

    private static string MidiPitchDisplayName(int pitch)
    {
        string[] names = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];
        int octave = (pitch / 12) - 1;
        return $"{pitch:000}  {names[pitch % 12]}{octave}";
    }

    private static string Humanize(string value) => value.Replace('-', ' ').Replace('_', ' ');

    internal static readonly string[] GeneralMidiProgramNames =
    [
        "Acoustic Grand Piano", "Bright Acoustic Piano", "Electric Grand Piano", "Honky-tonk Piano",
        "Electric Piano 1", "Electric Piano 2", "Harpsichord", "Clavinet",
        "Celesta", "Glockenspiel", "Music Box", "Vibraphone", "Marimba", "Xylophone", "Tubular Bells", "Dulcimer",
        "Drawbar Organ", "Percussive Organ", "Rock Organ", "Church Organ", "Reed Organ", "Accordion", "Harmonica", "Tango Accordion",
        "Acoustic Guitar Nylon", "Acoustic Guitar Steel", "Electric Guitar Jazz", "Electric Guitar Clean",
        "Electric Guitar Muted", "Overdriven Guitar", "Distortion Guitar", "Guitar Harmonics",
        "Acoustic Bass", "Electric Bass Finger", "Electric Bass Pick", "Fretless Bass", "Slap Bass 1", "Slap Bass 2", "Synth Bass 1", "Synth Bass 2",
        "Violin", "Viola", "Cello", "Contrabass", "Tremolo Strings", "Pizzicato Strings", "Orchestral Harp", "Timpani",
        "String Ensemble 1", "String Ensemble 2", "Synth Strings 1", "Synth Strings 2", "Choir Aahs", "Voice Oohs", "Synth Voice", "Orchestra Hit",
        "Trumpet", "Trombone", "Tuba", "Muted Trumpet", "French Horn", "Brass Section", "Synth Brass 1", "Synth Brass 2",
        "Soprano Sax", "Alto Sax", "Tenor Sax", "Baritone Sax", "Oboe", "English Horn", "Bassoon", "Clarinet",
        "Piccolo", "Flute", "Recorder", "Pan Flute", "Blown Bottle", "Shakuhachi", "Whistle", "Ocarina",
        "Lead 1 Square", "Lead 2 Sawtooth", "Lead 3 Calliope", "Lead 4 Chiff", "Lead 5 Charang", "Lead 6 Voice", "Lead 7 Fifths", "Lead 8 Bass and Lead",
        "Pad 1 New Age", "Pad 2 Warm", "Pad 3 Polysynth", "Pad 4 Choir", "Pad 5 Bowed", "Pad 6 Metallic", "Pad 7 Halo", "Pad 8 Sweep",
        "FX 1 Rain", "FX 2 Soundtrack", "FX 3 Crystal", "FX 4 Atmosphere", "FX 5 Brightness", "FX 6 Goblins", "FX 7 Echoes", "FX 8 Sci-Fi",
        "Sitar", "Banjo", "Shamisen", "Koto", "Kalimba", "Bag Pipe", "Fiddle", "Shanai",
        "Tinkle Bell", "Agogo", "Steel Drums", "Woodblock", "Taiko Drum", "Melodic Tom", "Synth Drum", "Reverse Cymbal",
        "Guitar Fret Noise", "Breath Noise", "Seashore", "Bird Tweet", "Telephone Ring", "Helicopter", "Applause", "Gunshot"
    ];
}

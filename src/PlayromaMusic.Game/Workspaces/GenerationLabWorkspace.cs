using Gum.Forms;
using Gum.Forms.Controls;
using Microsoft.Xna.Framework;
using PlayromaMusic.Core.GenerationLab;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Game.Ui;
using PlayromaMusic.Generators.Lab;
using PlayromaMusic.Generators.Presets;

namespace PlayromaMusic.Game.Workspaces;

/// <summary>
/// Compact paged algorithm-laboratory editor with exact-size custom buttons.
/// </summary>
internal sealed class GenerationLabWorkspace
{
    private enum InspectorPage
    {
        Graph,
        Source,
        Mapping,
        Midi
    }

    private readonly Action _toggleEnabled;
    private readonly Action _toggleLocked;
    private readonly Action _regenerate;
    private readonly Action _audition;
    private readonly Action<AlgorithmKind> _setAlgorithm;
    private readonly Action<string> _setPreset;
    private readonly Action<string> _selectParameter;
    private readonly Action<int> _nudgeParameter;
    private readonly Action _restorePreset;
    private readonly Action<ValueTransformKind> _setPitchTransform;
    private readonly Action<int> _setMinimumPitch;
    private readonly Action<int> _setMaximumPitch;
    private readonly Action<int> _setStepsPerBeat;
    private readonly Action<double> _setGate;
    private readonly Action<double> _setSwing;
    private readonly Action<int> _setProgram;
    private readonly Action<int> _setChannel;
    private readonly Action<bool> _setControlEnabled;
    private readonly Action<int> _setController;

    private readonly List<FrameworkElement> _allControls = new();
    private readonly List<FrameworkElement> _sourceControls = new();
    private readonly List<FrameworkElement> _mappingControls = new();
    private readonly List<FrameworkElement> _midiControls = new();

    private readonly Label _pageLabel = new() { Text = "Inspector page" };
    private readonly ChoiceField _pageField;
    private readonly Label _summaryLabel = new() { Text = "Voice" };

    private readonly Label _algorithmLabel = new() { Text = "Algorithm" };
    private readonly ChoiceField _algorithmField;
    private readonly Label _presetLabel = new() { Text = "Parameter preset" };
    private readonly ChoiceField _presetField;
    private readonly Label _parameterLabel = new() { Text = "Parameter" };
    private readonly ChoiceField _parameterField;
    private readonly Label _parameterValueLabel = new() { Text = "Value" };

    private readonly Label _transformLabel = new() { Text = "Pitch transform" };
    private readonly ChoiceField _transformField;
    private readonly Label _minimumPitchLabel = new() { Text = "Lowest pitch" };
    private readonly ChoiceField _minimumPitchField;
    private readonly Label _maximumPitchLabel = new() { Text = "Highest pitch" };
    private readonly ChoiceField _maximumPitchField;
    private readonly Label _stepsLabel = new() { Text = "Grid steps per beat" };
    private readonly ChoiceField _stepsField;
    private readonly Label _gateLabel = new() { Text = "Note gate threshold" };
    private readonly ChoiceField _gateField;
    private readonly Label _swingLabel = new() { Text = "Swing amount" };
    private readonly ChoiceField _swingField;

    private readonly Label _programLabel = new() { Text = "General MIDI instrument" };
    private readonly ChoiceField _programField;
    private readonly Label _channelLabel = new() { Text = "MIDI channel" };
    private readonly ChoiceField _channelField;
    private readonly CheckBox _controlEnabledCheckBox = new() { Text = "Generate MIDI controller data" };
    private readonly Label _controllerLabel = new() { Text = "Controller" };
    private readonly ChoiceField _controllerField;
    private readonly Label _midiHintLabel = new()
    {
        Text = "Long lists support wheel, arrows, page keys and dragging the scrollbar."
    };

    private Rectangle _enabledBounds;
    private Rectangle _lockedBounds;
    private Rectangle _regenerateBounds;
    private Rectangle _auditionBounds;
    private Rectangle _parameterDecreaseBounds;
    private Rectangle _parameterIncreaseBounds;
    private Rectangle _restorePresetBounds;
    private string _enabledText = "Disable";
    private string _lockedText = "Lock";
    private bool _auditionEnabled;
    private bool _parameterButtonsEnabled;

    private readonly AlgorithmKind[] _algorithms = Enum.GetValues<AlgorithmKind>();
    private readonly ValueTransformKind[] _transforms = Enum.GetValues<ValueTransformKind>();
    private IReadOnlyList<AlgorithmParameterPreset> _presets = Array.Empty<AlgorithmParameterPreset>();
    private string[] _parameterKeys = Array.Empty<string>();
    private string _voiceSignature = string.Empty;
    private bool _updating;
    private bool _visible;

    public GenerationLabWorkspace(
        ChoiceMenuController choices,
        Action toggleEnabled,
        Action toggleLocked,
        Action regenerate,
        Action audition,
        Action<AlgorithmKind> setAlgorithm,
        Action<string> setPreset,
        Action<string> selectParameter,
        Action<int> nudgeParameter,
        Action restorePreset,
        Action<ValueTransformKind> setPitchTransform,
        Action<int> setMinimumPitch,
        Action<int> setMaximumPitch,
        Action<int> setStepsPerBeat,
        Action<double> setGate,
        Action<double> setSwing,
        Action<int> setProgram,
        Action<int> setChannel,
        Action<bool> setControlEnabled,
        Action<int> setController)
    {
        _toggleEnabled = toggleEnabled;
        _toggleLocked = toggleLocked;
        _regenerate = regenerate;
        _audition = audition;
        _setAlgorithm = setAlgorithm;
        _setPreset = setPreset;
        _selectParameter = selectParameter;
        _nudgeParameter = nudgeParameter;
        _restorePreset = restorePreset;
        _setPitchTransform = setPitchTransform;
        _setMinimumPitch = setMinimumPitch;
        _setMaximumPitch = setMaximumPitch;
        _setStepsPerBeat = setStepsPerBeat;
        _setGate = setGate;
        _setSwing = setSwing;
        _setProgram = setProgram;
        _setChannel = setChannel;
        _setControlEnabled = setControlEnabled;
        _setController = setController;

        _pageField = choices.Create("lab.page", _ => ApplyPageVisibility(), 6);
        _algorithmField = choices.Create("lab.algorithm", index => _setAlgorithm(_algorithms[index]), 10);
        _presetField = choices.Create("lab.preset", index =>
        {
            if (index >= 0 && index < _presets.Count) _setPreset(_presets[index].Id);
        }, 12);
        _parameterField = choices.Create("lab.parameter", index =>
        {
            if (index >= 0 && index < _parameterKeys.Length) _selectParameter(_parameterKeys[index]);
        }, 12);
        _transformField = choices.Create("lab.transform", index => _setPitchTransform(_transforms[index]), 12);
        _minimumPitchField = choices.Create("lab.minimumPitch", index => _setMinimumPitch(index), 14);
        _maximumPitchField = choices.Create("lab.maximumPitch", index => _setMaximumPitch(index), 14);
        _stepsField = choices.Create("lab.steps", index => _setStepsPerBeat(index + 1), 12);
        _gateField = choices.Create("lab.gate", index => _setGate(index * 0.05), 12);
        _swingField = choices.Create("lab.swing", index => _setSwing(index * 0.05), 12);
        _programField = choices.Create("lab.program", index => _setProgram(index), 14);
        _channelField = choices.Create("lab.channel", index => _setChannel(index), 12);
        _controllerField = choices.Create("lab.controller", index => _setController(index), 14);

        _pageField.SetItems(["Graph overview", "Source algorithm", "Pitch and rhythm", "MIDI and control"]);
        _pageField.SetSelectedIndexSilently(0);
        _algorithmField.SetItems(_algorithms.Select(AlgorithmDisplayName));
        _transformField.SetItems(_transforms.Select(TransformDisplayName));
        string[] pitches = Enumerable.Range(0, 128).Select(MidiPitchDisplayName).ToArray();
        _minimumPitchField.SetItems(pitches);
        _maximumPitchField.SetItems(pitches);
        _stepsField.SetItems(Enumerable.Range(1, 32).Select(value => value.ToString()));
        _gateField.SetItems(Enumerable.Range(0, 21).Select(index => (index * 0.05).ToString("0.00")));
        _swingField.SetItems(Enumerable.Range(0, 20).Select(index => (index * 0.05).ToString("0.00")));
        _programField.SetItems(ComposerWorkspace.GeneralMidiProgramNames.Select((name, index) => $"{index + 1:000}  {name}"));
        _channelField.SetItems(Enumerable.Range(0, 16).Select(channel => channel == 9 ? "Channel 10  Percussion" : $"Channel {channel + 1}"));
        _controllerField.SetItems(Enumerable.Range(0, 128).Select(controller => $"{controller:000}  {ControllerDisplayName(controller)}"));

        AddAlways(_pageLabel);
        AddAlways(_summaryLabel);

        AddPage(_algorithmLabel, _sourceControls);
        AddPage(_presetLabel, _sourceControls);
        AddPage(_parameterLabel, _sourceControls);
        AddPage(_parameterValueLabel, _sourceControls);

        AddPage(_transformLabel, _mappingControls);
        AddPage(_minimumPitchLabel, _mappingControls);
        AddPage(_maximumPitchLabel, _mappingControls);
        AddPage(_stepsLabel, _mappingControls);
        AddPage(_gateLabel, _mappingControls);
        AddPage(_swingLabel, _mappingControls);

        AddPage(_programLabel, _midiControls);
        AddPage(_channelLabel, _midiControls);
        AddPage(_controlEnabledCheckBox, _midiControls);
        AddPage(_controllerLabel, _midiControls);
        AddPage(_midiHintLabel, _midiControls);

        _controlEnabledCheckBox.Checked += (_, _) => { if (!_updating) _setControlEnabled(true); };
        _controlEnabledCheckBox.Unchecked += (_, _) => { if (!_updating) _setControlEnabled(false); };

        SetVisible(false);
    }

    public bool IsGraphPage => _pageField.SelectedIndex <= (int)InspectorPage.Graph;

    public int GraphTop => 304;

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

        if ((InspectorPage)Math.Clamp(_pageField.SelectedIndex, 0, 3) == InspectorPage.Source)
        {
            yield return new UiButton { Label = "Decrease", Bounds = _parameterDecreaseBounds, Click = () => _nudgeParameter(-1), Enabled = () => _parameterButtonsEnabled };
            yield return new UiButton { Label = "Increase", Bounds = _parameterIncreaseBounds, Click = () => _nudgeParameter(1), Enabled = () => _parameterButtonsEnabled };
            yield return new UiButton { Label = "Restore preset", Bounds = _restorePresetBounds, Click = _restorePreset };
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
        LayoutField(_algorithmLabel, _algorithmField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_presetLabel, _presetField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_parameterLabel, _parameterField, ref y, x, contentWidth, labelHeight, fieldHeight);
        Position(_parameterValueLabel, x, y, contentWidth, 22);
        y += 26;
        _parameterDecreaseBounds = new Rectangle(x, y, 159, 26);
        _parameterIncreaseBounds = new Rectangle(x + 167, y, 159, 26);
        y += 32;
        _restorePresetBounds = new Rectangle(x, y, contentWidth, 26);

        y = 304;
        LayoutField(_transformLabel, _transformField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_minimumPitchLabel, _minimumPitchField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_maximumPitchLabel, _maximumPitchField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_stepsLabel, _stepsField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_gateLabel, _gateField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_swingLabel, _swingField, ref y, x, contentWidth, labelHeight, fieldHeight);

        y = 304;
        LayoutField(_programLabel, _programField, ref y, x, contentWidth, labelHeight, fieldHeight);
        LayoutField(_channelLabel, _channelField, ref y, x, contentWidth, labelHeight, fieldHeight);
        Position(_controlEnabledCheckBox, x, y + 1, contentWidth, 26);
        y += 34;
        LayoutField(_controllerLabel, _controllerField, ref y, x, contentWidth, labelHeight, fieldHeight);
        Position(_midiHintLabel, x, y + 2, contentWidth, Math.Max(45, height - y - 42));
    }

    public void Update(ProjectDocument project, int selectedVoiceIndex, int selectedParameterIndex)
    {
        if (!_visible || project.GenerationLab.Voices.Count == 0) return;

        int index = Math.Clamp(selectedVoiceIndex, 0, project.GenerationLab.Voices.Count - 1);
        AlgorithmVoiceDefinition voice = project.GenerationLab.Voices[index];
        SongTrack? track = LabGenerationService.GetTrack(project, voice.Id);

        _summaryLabel.Text =
            $"{voice.Name}  |  {(voice.Enabled ? "Enabled" : "Disabled")}  |  {(voice.Locked ? "Locked" : "Open")}\n" +
            $"{voice.Role}  |  {track?.NoteCount ?? 0} notes  |  revision {voice.Revision}";
        _enabledText = voice.Enabled ? "Disable" : "Enable";
        _lockedText = voice.Locked ? "Unlock" : "Lock";
        _auditionEnabled = track is not null;
        _algorithmField.SetSelectedIndexSilently(Math.Max(0, Array.IndexOf(_algorithms, voice.Algorithm)));
        RefreshPresetAndParameterLists(voice, selectedParameterIndex);

        ValueTransformKind transform = voice.Graph.Nodes
            .FirstOrDefault(node => string.Equals(node.Id, "pitch-shaper", StringComparison.OrdinalIgnoreCase))?.Kind
            ?? ValueTransformKind.Normalize;
        _transformField.SetSelectedIndexSilently(Math.Max(0, Array.IndexOf(_transforms, transform)));
        _minimumPitchField.SetSelectedIndexSilently(Math.Clamp(voice.PitchMapping.MinimumMidiPitch, 0, 127));
        _maximumPitchField.SetSelectedIndexSilently(Math.Clamp(voice.PitchMapping.MaximumMidiPitch, 0, 127));
        _stepsField.SetSelectedIndexSilently(Math.Clamp(voice.RhythmMapping.StepsPerBeat, 1, 32) - 1);
        _gateField.SetSelectedIndexSilently(Math.Clamp((int)Math.Round(voice.RhythmMapping.GateThreshold / 0.05), 0, 20));
        _swingField.SetSelectedIndexSilently(Math.Clamp((int)Math.Round(voice.RhythmMapping.Swing / 0.05), 0, 19));
        _programField.SetSelectedIndexSilently(Math.Clamp(voice.GeneralMidiProgram, 0, 127));
        _channelField.SetSelectedIndexSilently(Math.Clamp(voice.MidiChannel, 0, 15));
        _updating = true;
        try
        {
            _controlEnabledCheckBox.IsChecked = voice.ControlChangeMapping.Enabled;
        }
        finally
        {
            _updating = false;
        }
        _controllerField.SetSelectedIndexSilently(Math.Clamp(voice.ControlChangeMapping.ControllerNumber, 0, 127));
        ApplyPageVisibility();
    }

    private void RefreshPresetAndParameterLists(AlgorithmVoiceDefinition voice, int selectedParameterIndex)
    {
        string signature = $"{voice.Id}|{voice.Algorithm}|{string.Join(";", voice.AlgorithmParameters.Keys.OrderBy(key => key, StringComparer.OrdinalIgnoreCase))}";
        if (!string.Equals(_voiceSignature, signature, StringComparison.Ordinal))
        {
            _voiceSignature = signature;
            _presets = AlgorithmParameterPresetLibrary.GetFor(voice.Algorithm);
            _presetField.SetItems(_presets.Select(preset => preset.Name));
            _parameterKeys = voice.AlgorithmParameters.Keys.OrderBy(key => key, StringComparer.OrdinalIgnoreCase).ToArray();
            _parameterField.SetItems(_parameterKeys.Select(Humanize));
        }

        int presetIndex = -1;
        for (int index = 0; index < _presets.Count; index++)
        {
            if (string.Equals(_presets[index].Id, voice.ParameterPresetId, StringComparison.OrdinalIgnoreCase))
            {
                presetIndex = index;
                break;
            }
        }
        _presetField.SetSelectedIndexSilently(Math.Max(0, presetIndex));

        int parameterIndex = _parameterKeys.Length == 0 ? -1 : Math.Clamp(selectedParameterIndex, 0, _parameterKeys.Length - 1);
        _parameterField.SetSelectedIndexSilently(Math.Max(0, parameterIndex));
        _parameterButtonsEnabled = parameterIndex >= 0;
        if (parameterIndex >= 0)
        {
            string key = _parameterKeys[parameterIndex];
            _parameterValueLabel.Text = $"Current value:  {Humanize(key)} = {voice.AlgorithmParameters[key]:0.#####}";
        }
        else
        {
            _parameterValueLabel.Text = "This algorithm has no editable parameters.";
        }
    }

    private void ApplyPageVisibility()
    {
        foreach (FrameworkElement control in _allControls) control.Visual.Visible = _visible;
        InspectorPage page = (InspectorPage)Math.Clamp(_pageField.SelectedIndex, 0, 3);
        SetPageVisible(_sourceControls, _visible && page == InspectorPage.Source);
        SetPageVisible(_mappingControls, _visible && page == InspectorPage.Mapping);
        SetPageVisible(_midiControls, _visible && page == InspectorPage.Midi);

        _pageField.Visible = _visible;
        _algorithmField.Visible = _visible && page == InspectorPage.Source;
        _presetField.Visible = _algorithmField.Visible;
        _parameterField.Visible = _algorithmField.Visible;
        _transformField.Visible = _visible && page == InspectorPage.Mapping;
        _minimumPitchField.Visible = _transformField.Visible;
        _maximumPitchField.Visible = _transformField.Visible;
        _stepsField.Visible = _transformField.Visible;
        _gateField.Visible = _transformField.Visible;
        _swingField.Visible = _transformField.Visible;
        _programField.Visible = _visible && page == InspectorPage.Midi;
        _channelField.Visible = _programField.Visible;
        _controllerField.Visible = _programField.Visible;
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

    private static string AlgorithmDisplayName(AlgorithmKind algorithm) => algorithm switch
    {
        AlgorithmKind.ThueMorse => "Thue-Morse sequence",
        AlgorithmKind.Collatz => "Collatz sequence",
        AlgorithmKind.Logistic => "Logistic map",
        AlgorithmKind.Henon => "Henon attractor",
        AlgorithmKind.Lorenz => "Lorenz attractor",
        AlgorithmKind.Hopalong => "Hopalong attractor",
        AlgorithmKind.PinkNoise => "1/f pink noise",
        AlgorithmKind.RandomWalk => "Random walk",
        AlgorithmKind.CellularAutomata => "Cellular automata",
        _ => algorithm.ToString()
    };

    private static string TransformDisplayName(ValueTransformKind transform) => Humanize(transform.ToString());

    private static string MidiPitchDisplayName(int pitch)
    {
        string[] names = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];
        int octave = (pitch / 12) - 1;
        return $"{pitch:000}  {names[pitch % 12]}{octave}";
    }

    private static string Humanize(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        System.Text.StringBuilder builder = new();
        for (int index = 0; index < value.Length; index++)
        {
            char character = value[index];
            if (index > 0 && char.IsUpper(character) && !char.IsUpper(value[index - 1])) builder.Append(' ');
            builder.Append(character);
        }
        return builder.ToString().Replace('-', ' ').Replace('_', ' ');
    }

    private static string ControllerDisplayName(int controller) => controller switch
    {
        0 => "Bank Select MSB",
        1 => "Modulation Wheel",
        2 => "Breath Controller",
        4 => "Foot Controller",
        5 => "Portamento Time",
        6 => "Data Entry MSB",
        7 => "Channel Volume",
        8 => "Balance",
        10 => "Pan",
        11 => "Expression",
        12 => "Effect Control 1",
        13 => "Effect Control 2",
        16 => "General Purpose 1",
        17 => "General Purpose 2",
        18 => "General Purpose 3",
        19 => "General Purpose 4",
        32 => "Bank Select LSB",
        64 => "Sustain Pedal",
        65 => "Portamento",
        66 => "Sostenuto",
        67 => "Soft Pedal",
        68 => "Legato Footswitch",
        69 => "Hold 2",
        70 => "Sound Variation",
        71 => "Timbre / Resonance",
        72 => "Release Time",
        73 => "Attack Time",
        74 => "Brightness / Cutoff",
        75 => "Decay Time",
        76 => "Vibrato Rate",
        77 => "Vibrato Depth",
        78 => "Vibrato Delay",
        80 => "General Purpose 5",
        81 => "General Purpose 6",
        82 => "General Purpose 7",
        83 => "General Purpose 8",
        84 => "Portamento Control",
        91 => "Reverb Send",
        92 => "Tremolo Depth",
        93 => "Chorus Send",
        94 => "Detune / Celeste",
        95 => "Phaser Depth",
        120 => "All Sound Off",
        121 => "Reset Controllers",
        123 => "All Notes Off",
        _ => "Controller"
    };
}

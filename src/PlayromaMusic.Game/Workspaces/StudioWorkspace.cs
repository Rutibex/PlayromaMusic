using Gum.Forms;
using Gum.Forms.Controls;
using Microsoft.Xna.Framework;
using PlayromaMusic.Audio.Engine;
using PlayromaMusic.Audio.SoundFonts;
using PlayromaMusic.Core.Audio;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Game.Ui;

namespace PlayromaMusic.Game.Workspaces;

internal sealed class StudioWorkspace
{
    private readonly List<FrameworkElement> _controls = new();
    private readonly Action _play;
    private readonly Action _pause;
    private readonly Action _stop;
    private readonly Action _audition;
    private readonly Action _renderWav;
    private readonly Action _rescanSoundFonts;
    private readonly Action<int> _selectTrack;
    private readonly Action<SynthBackendPreference> _selectBackend;
    private readonly Action<string> _selectSoundFont;
    private readonly Action<double> _setMasterVolume;
    private readonly Action<double> _seekNormalized;
    private readonly Action<bool> _setLoop;
    private readonly Action<bool> _setAutoAudition;
    private readonly Action<bool> _setMute;
    private readonly Action<bool> _setSolo;
    private readonly Action<double> _setTrackVolume;
    private readonly Action<double> _setTrackPan;

    private readonly ChoiceField _backendField;
    private readonly ChoiceField _soundFontField;
    private readonly ChoiceField _trackField;
    private readonly Slider _positionSlider = new() { Minimum = 0, Maximum = 1 };
    private readonly Slider _masterSlider = new() { Minimum = 0, Maximum = 1.5 };
    private readonly Slider _trackVolumeSlider = new() { Minimum = 0, Maximum = 1.5 };
    private readonly Slider _trackPanSlider = new() { Minimum = -1, Maximum = 1 };
    private readonly CheckBox _loopCheckBox = new() { Text = "Loop" };
    private readonly CheckBox _autoAuditionCheckBox = new() { Text = "Auto audition" };
    private readonly CheckBox _muteCheckBox = new() { Text = "Mute" };
    private readonly CheckBox _soloCheckBox = new() { Text = "Solo" };
    private readonly Label _transportLabel = new() { Text = "STOPPED  00:00 / 00:00" };
    private readonly Label _backendLabel = new() { Text = "Backend" };
    private readonly Label _soundFontLabel = new() { Text = "SoundFont" };
    private readonly Label _masterLabel = new() { Text = "Master" };
    private readonly Label _trackLabel = new() { Text = "Track" };
    private readonly Label _volumeLabel = new() { Text = "Volume" };
    private readonly Label _panLabel = new() { Text = "Pan" };
    private readonly Label _diagnosticsLabel = new() { Text = "Audio diagnostics" };

    private Rectangle _playBounds;
    private Rectangle _pauseBounds;
    private Rectangle _stopBounds;
    private Rectangle _auditionBounds;
    private Rectangle _rescanBounds;
    private Rectangle _renderBounds;

    private IReadOnlyList<SoundFontDescriptor> _soundFonts = Array.Empty<SoundFontDescriptor>();
    private string _trackSignature = string.Empty;
    private bool _updating;
    private bool _visible;

    public StudioWorkspace(
        ChoiceMenuController choices,
        Action play,
        Action pause,
        Action stop,
        Action audition,
        Action renderWav,
        Action rescanSoundFonts,
        Action<int> selectTrack,
        Action<SynthBackendPreference> selectBackend,
        Action<string> selectSoundFont,
        Action<double> setMasterVolume,
        Action<double> seekNormalized,
        Action<bool> setLoop,
        Action<bool> setAutoAudition,
        Action<bool> setMute,
        Action<bool> setSolo,
        Action<double> setTrackVolume,
        Action<double> setTrackPan)
    {
        _play = play;
        _pause = pause;
        _stop = stop;
        _audition = audition;
        _renderWav = renderWav;
        _rescanSoundFonts = rescanSoundFonts;
        _selectTrack = selectTrack;
        _selectBackend = selectBackend;
        _selectSoundFont = selectSoundFont;
        _setMasterVolume = setMasterVolume;
        _seekNormalized = seekNormalized;
        _setLoop = setLoop;
        _setAutoAudition = setAutoAudition;
        _setMute = setMute;
        _setSolo = setSolo;
        _setTrackVolume = setTrackVolume;
        _setTrackPan = setTrackPan;

        _backendField = choices.Create("studio.backend", index => _selectBackend((SynthBackendPreference)index), 6);
        _soundFontField = choices.Create("studio.soundfont", index =>
        {
            if (index >= 0 && index < _soundFonts.Count) _selectSoundFont(_soundFonts[index].FullPath);
        }, 12);
        _trackField = choices.Create("studio.track", index => _selectTrack(index), 12);
        _backendField.SetItems(["Auto", "FluidSynth", "MeltySynth"]);

        Add(_loopCheckBox);
        Add(_autoAuditionCheckBox);
        Add(_transportLabel);
        Add(_positionSlider);
        Add(_backendLabel);
        Add(_soundFontLabel);
        Add(_masterLabel);
        Add(_masterSlider);
        Add(_trackLabel);
        Add(_muteCheckBox);
        Add(_soloCheckBox);
        Add(_volumeLabel);
        Add(_trackVolumeSlider);
        Add(_panLabel);
        Add(_trackPanSlider);
        Add(_diagnosticsLabel);

        _positionSlider.ValueChanged += (_, _) => { if (!_updating) _seekNormalized(_positionSlider.Value); };
        _masterSlider.ValueChanged += (_, _) => { if (!_updating) _setMasterVolume(_masterSlider.Value); };
        _trackVolumeSlider.ValueChanged += (_, _) => { if (!_updating) _setTrackVolume(_trackVolumeSlider.Value); };
        _trackPanSlider.ValueChanged += (_, _) => { if (!_updating) _setTrackPan(_trackPanSlider.Value); };
        _loopCheckBox.Checked += (_, _) => { if (!_updating) _setLoop(true); };
        _loopCheckBox.Unchecked += (_, _) => { if (!_updating) _setLoop(false); };
        _autoAuditionCheckBox.Checked += (_, _) => { if (!_updating) _setAutoAudition(true); };
        _autoAuditionCheckBox.Unchecked += (_, _) => { if (!_updating) _setAutoAudition(false); };
        _muteCheckBox.Checked += (_, _) => { if (!_updating) _setMute(true); };
        _muteCheckBox.Unchecked += (_, _) => { if (!_updating) _setMute(false); };
        _soloCheckBox.Checked += (_, _) => { if (!_updating) _setSolo(true); };
        _soloCheckBox.Unchecked += (_, _) => { if (!_updating) _setSolo(false); };

        SetVisible(false);
    }

    public int InspectorLeft(int width) => Math.Max(480, width - 344);

    public int ContentTop => 174;

    public IEnumerable<UiButton> BuildButtons()
    {
        if (!_visible)
        {
            yield break;
        }

        yield return new UiButton { Label = "Play", Bounds = _playBounds, Click = _play };
        yield return new UiButton { Label = "Pause", Bounds = _pauseBounds, Click = _pause };
        yield return new UiButton { Label = "Stop", Bounds = _stopBounds, Click = _stop };
        yield return new UiButton { Label = "Audition", Bounds = _auditionBounds, Click = _audition };
        yield return new UiButton { Label = "Rescan", Bounds = _rescanBounds, Click = _rescanSoundFonts };
        yield return new UiButton { Label = "Render WAV", Bounds = _renderBounds, Click = _renderWav };
    }

    public void SetVisible(bool visible)
    {
        _visible = visible;
        foreach (FrameworkElement control in _controls) control.Visual.Visible = visible;
        _backendField.Visible = visible;
        _soundFontField.Visible = visible;
        _trackField.Visible = visible;
    }

    public void Relayout(int width, int height)
    {
        if (!_visible) return;

        int rightX = InspectorLeft(width);
        int leftWidth = Math.Max(520, rightX - 30);

        _playBounds = new Rectangle(18, 100, 58, 26);
        _pauseBounds = new Rectangle(82, 100, 58, 26);
        _stopBounds = new Rectangle(146, 100, 58, 26);
        _auditionBounds = new Rectangle(210, 100, 88, 26);
        Position(_loopCheckBox, 310, 100, 70, 26);
        Position(_autoAuditionCheckBox, 386, 100, 128, 26);
        _transportLabel.X = 526;
        _transportLabel.Y = 105;
        _transportLabel.Width = Math.Max(180, leftWidth - 536);
        Position(_positionSlider, 18, 134, Math.Max(420, leftWidth - 18), 22);

        _backendLabel.X = rightX;
        _backendLabel.Y = 100;
        _backendLabel.Width = 96;
        _backendField.Bounds = new Rectangle(rightX, 120, 320, 27);
        _soundFontLabel.X = rightX;
        _soundFontLabel.Y = 153;
        _soundFontLabel.Width = 120;
        _soundFontField.Bounds = new Rectangle(rightX, 173, 232, 27);
        _rescanBounds = new Rectangle(rightX + 238, 173, 82, 27);
        _masterLabel.X = rightX;
        _masterLabel.Y = 207;
        _masterLabel.Width = 120;
        Position(_masterSlider, rightX, 227, 320, 22);

        _trackLabel.X = rightX;
        _trackLabel.Y = 258;
        _trackLabel.Width = 120;
        _trackField.Bounds = new Rectangle(rightX, 278, 320, 27);
        Position(_muteCheckBox, rightX, 311, 88, 26);
        Position(_soloCheckBox, rightX + 96, 311, 88, 26);
        _volumeLabel.X = rightX;
        _volumeLabel.Y = 344;
        _volumeLabel.Width = 120;
        Position(_trackVolumeSlider, rightX, 364, 320, 22);
        _panLabel.X = rightX;
        _panLabel.Y = 397;
        _panLabel.Width = 120;
        Position(_trackPanSlider, rightX, 417, 320, 22);
        _renderBounds = new Rectangle(rightX, 452, 112, 27);

        int diagnosticsY = Math.Max(498, height - 132);
        _diagnosticsLabel.X = rightX;
        _diagnosticsLabel.Y = diagnosticsY;
        _diagnosticsLabel.Width = 320;
        _diagnosticsLabel.Height = Math.Max(66, height - diagnosticsY - 42);
    }

    public void Update(
        ProjectDocument project,
        int selectedTrackIndex,
        IReadOnlyList<SoundFontDescriptor> soundFonts,
        AudioEngineDiagnostics diagnostics,
        int pendingMonoGameBuffers,
        string status)
    {
        _updating = true;
        try
        {
            _masterSlider.Value = project.Audio.MasterVolume;
            _loopCheckBox.IsChecked = project.Audio.LoopEnabled;
            _autoAuditionCheckBox.IsChecked = project.Audio.AutoAuditionAfterEdit;
            _backendField.SetSelectedIndexSilently((int)project.Audio.PreferredBackend);
            _positionSlider.Value = diagnostics.LengthSamples <= 0
                ? 0
                : Math.Clamp(diagnostics.PositionSamples / (double)diagnostics.LengthSamples, 0.0, 1.0);

            if (!ReferenceEquals(_soundFonts, soundFonts) || _soundFonts.Count != soundFonts.Count)
            {
                _soundFonts = soundFonts;
                _soundFontField.SetItems(soundFonts.Select(soundFont => soundFont.DisplayName));
            }

            int soundFontIndex = -1;
            for (int index = 0; index < soundFonts.Count; index++)
            {
                if (string.Equals(soundFonts[index].FullPath, project.Audio.SoundFontPath, StringComparison.OrdinalIgnoreCase))
                {
                    soundFontIndex = index;
                    break;
                }
            }
            if (soundFonts.Count > 0) _soundFontField.SetSelectedIndexSilently(Math.Max(0, soundFontIndex));
            _soundFontField.IsEnabled = soundFonts.Count > 0;

            string nextSignature = string.Join("|", project.Song.Tracks.Select(track => $"{track.Id}:{track.Name}:{track.Role}"));
            if (!string.Equals(_trackSignature, nextSignature, StringComparison.Ordinal))
            {
                _trackSignature = nextSignature;
                _trackField.SetItems(project.Song.Tracks.Select(item => $"{item.Name} - {item.Role}"));
            }

            if (project.Song.Tracks.Count > 0)
            {
                int index = Math.Clamp(selectedTrackIndex, 0, project.Song.Tracks.Count - 1);
                _trackField.SetSelectedIndexSilently(index);
                SongTrack track = project.Song.Tracks[index];
                _muteCheckBox.IsChecked = track.Muted;
                _soloCheckBox.IsChecked = track.Solo;
                _trackVolumeSlider.Value = track.Volume;
                _trackPanSlider.Value = track.Pan;
            }

            _transportLabel.Text = $"{diagnostics.TransportState.ToString().ToUpperInvariant()}  {FormatTime(diagnostics.Position)} / {FormatTime(diagnostics.Length)}";
            string fallback = string.IsNullOrWhiteSpace(diagnostics.LastError) ? string.Empty : "\n" + Shorten(diagnostics.LastError.Replace("\n", " ", StringComparison.Ordinal), 54);
            _diagnosticsLabel.Text =
                $"{diagnostics.BackendName}\n" +
                $"PCM {pendingMonoGameBuffers}/{diagnostics.PreparedBufferCount}  UNDERRUNS {diagnostics.UnderrunCount}\n" +
                $"RENDER {diagnostics.LastRenderMilliseconds:0.00} ms  PEAK {diagnostics.PeakLevel:0.000}\n" +
                Shorten(status.Replace("\n", " ", StringComparison.Ordinal), 54) + fallback;
        }
        finally
        {
            _updating = false;
        }
    }

    private void Add(FrameworkElement control)
    {
        control.AddToRoot();
        _controls.Add(control);
    }

    private static void Position(FrameworkElement control, float x, float y, float width, float height)
    {
        control.X = x;
        control.Y = y;
        control.Width = width;
        control.Height = height;
    }

    private static string Shorten(string text, int maximum) =>
        text.Length <= maximum ? text : text[..Math.Max(0, maximum - 3)] + "...";

    private static string FormatTime(TimeSpan time) =>
        time.TotalHours >= 1
            ? $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
}

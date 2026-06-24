using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.ReferenceAnalysis;
using PlayromaMusic.Game.Rendering;
using PlayromaMusic.Game.Ui;

namespace PlayromaMusic.Game.Workspaces;

internal enum ReferenceWorkbenchPage
{
    Import,
    Roles,
    Form,
    Harmony,
    Motifs,
    Rhythm,
    Arrangement,
    Blueprint,
    Descendants,
    Corpus
}

internal sealed class ReferenceMidiWorkspace
{
    private readonly Func<IReadOnlyList<string>> _listMidi;
    private readonly Func<IReadOnlyList<string>> _listBlueprints;
    private readonly Action<string> _analyzeMidi;
    private readonly Action<string> _loadBlueprint;
    private readonly Action<ReferenceGenerationMode, string> _generate;
    private readonly Action<ReferenceGenerationMode> _setMode;
    private readonly Action<ReferenceInstrumentationPolicy> _setInstrumentationPolicy;
    private readonly Action _saveBlueprint;
    private readonly Action _nextRadio;
    private readonly Action _analyzeCorpus;
    private readonly Action _exportCorpusStyle;
    private readonly Action<string, int> _cycleTrackRole;
    private readonly Action<string> _toggleTrackIgnored;
    private readonly Action<string, int> _resizeSection;
    private readonly Action<string> _splitSection;
    private readonly Action<string> _mergeSection;
    private readonly Action<ReferenceBlueprintDimension, double> _setPreservation;
    private readonly Action<ReferenceOriginalityPolicy> _setOriginality;

    private readonly ChoiceField _pageField;
    private readonly ChoiceField _midiField;
    private readonly ChoiceField _blueprintField;
    private readonly ChoiceField _modeField;
    private readonly ChoiceField _instrumentationField;
    private readonly ChoiceField _styleField;
    private readonly ChoiceField _trackField;
    private readonly ChoiceField _sectionField;
    private readonly ChoiceField _dimensionField;
    private readonly ChoiceField _preservationField;
    private readonly ChoiceField _originalityField;

    private ProjectDocument? _project;
    private bool _visible;
    private IReadOnlyList<string> _midiPaths = Array.Empty<string>();
    private IReadOnlyList<string> _blueprintPaths = Array.Empty<string>();

    private Rectangle _rescanBounds;
    private Rectangle _analyzeBounds;
    private Rectangle _loadBounds;
    private Rectangle _saveBounds;
    private Rectangle _generateBounds;
    private Rectangle _radioBounds;
    private Rectangle _cycleRoleBounds;
    private Rectangle _ignoreBounds;
    private Rectangle _shorterBounds;
    private Rectangle _longerBounds;
    private Rectangle _splitBounds;
    private Rectangle _mergeBounds;
    private Rectangle _applyPreservationBounds;
    private Rectangle _analyzeCorpusBounds;
    private Rectangle _exportCorpusStyleBounds;

    private Rectangle _controlPanelBounds;
    private Rectangle _controlViewport;
    private Rectangle _contentPanelBounds;
    private Rectangle _contentTextViewport;
    private Rectangle _controlScrollBar;
    private Rectangle _controlScrollUp;
    private Rectangle _controlScrollDown;
    private Rectangle _controlScrollTrack;
    private Rectangle _controlScrollThumb;
    private Rectangle _contentScrollBar;
    private Rectangle _contentScrollUp;
    private Rectangle _contentScrollDown;
    private Rectangle _contentScrollTrack;
    private Rectangle _contentScrollThumb;
    private int _controlScrollOffset;
    private int _controlMaxScroll;
    private int _contentMaxScroll;
    private int _visibleContentLines = 1;
    private readonly int[] _pageScrollOffsets = new int[Enum.GetValues<ReferenceWorkbenchPage>().Length];
    private bool _draggingControlThumb;
    private bool _draggingContentThumb;
    private int _scrollThumbGrabOffset;

    private const int ScrollBarWidth = 20;
    private const int ScrollButtonHeight = 20;
    private const int ContentLineHeight = 17;
    private const int ControlWheelStep = 76;
    private const int ContentWheelStep = 3;

    private static readonly int[] PreservationValues = [0, 10, 20, 35, 50, 65, 80, 90, 100];

    public ReferenceMidiWorkspace(
        ChoiceMenuController choices,
        Func<IReadOnlyList<string>> listMidi,
        Func<IReadOnlyList<string>> listBlueprints,
        Action<string> analyzeMidi,
        Action<string> loadBlueprint,
        Action<ReferenceGenerationMode, string> generate,
        Action<ReferenceGenerationMode> setMode,
        Action<ReferenceInstrumentationPolicy> setInstrumentationPolicy,
        Action saveBlueprint,
        Action nextRadio,
        Action analyzeCorpus,
        Action exportCorpusStyle,
        Action<string, int> cycleTrackRole,
        Action<string> toggleTrackIgnored,
        Action<string, int> resizeSection,
        Action<string> splitSection,
        Action<string> mergeSection,
        Action<ReferenceBlueprintDimension, double> setPreservation,
        Action<ReferenceOriginalityPolicy> setOriginality,
        IReadOnlyList<string> styleIds)
    {
        _listMidi = listMidi;
        _listBlueprints = listBlueprints;
        _analyzeMidi = analyzeMidi;
        _loadBlueprint = loadBlueprint;
        _generate = generate;
        _setMode = setMode;
        _setInstrumentationPolicy = setInstrumentationPolicy;
        _saveBlueprint = saveBlueprint;
        _nextRadio = nextRadio;
        _analyzeCorpus = analyzeCorpus;
        _exportCorpusStyle = exportCorpusStyle;
        _cycleTrackRole = cycleTrackRole;
        _toggleTrackIgnored = toggleTrackIgnored;
        _resizeSection = resizeSection;
        _splitSection = splitSection;
        _mergeSection = mergeSection;
        _setPreservation = setPreservation;
        _setOriginality = setOriginality;

        _pageField = choices.Create("reference.page", _ => { }, 12);
        _midiField = choices.Create("reference.midi", _ => { }, 18);
        _blueprintField = choices.Create("reference.blueprint", _ => { }, 18);
        _modeField = choices.Create("reference.mode", index => _setMode((ReferenceGenerationMode)Math.Clamp(index, 0, Enum.GetValues<ReferenceGenerationMode>().Length - 1)), 8);
        _instrumentationField = choices.Create("reference.instrumentation", index => _setInstrumentationPolicy((ReferenceInstrumentationPolicy)Math.Clamp(index, 0, Enum.GetValues<ReferenceInstrumentationPolicy>().Length - 1)), 8);
        _styleField = choices.Create("reference.style", _ => { }, 16);
        _trackField = choices.Create("reference.track", _ => { }, 18);
        _sectionField = choices.Create("reference.section", _ => { }, 18);
        _dimensionField = choices.Create("reference.dimension", _ => { }, 12);
        _preservationField = choices.Create("reference.preservation", _ => { }, 10);
        _originalityField = choices.Create("reference.originality", index => _setOriginality((ReferenceOriginalityPolicy)Math.Clamp(index, 0, Enum.GetValues<ReferenceOriginalityPolicy>().Length - 1)), 8);

        _pageField.SetItems(Enum.GetNames<ReferenceWorkbenchPage>().Select(Humanize));
        _modeField.SetItems(Enum.GetNames<ReferenceGenerationMode>().Select(value => "Mode: " + Humanize(value)));
        _instrumentationField.SetItems(Enum.GetNames<ReferenceInstrumentationPolicy>().Select(value => "Instruments: " + Humanize(value)));
        _styleField.SetItems(new[] { "Style: blueprint/default" }.Concat(styleIds.Select(value => "Style: " + value)));
        _dimensionField.SetItems(Enum.GetNames<ReferenceBlueprintDimension>().Select(value => "Preserve: " + Humanize(value)));
        _preservationField.SetItems(PreservationValues.Select(value => $"Amount: {value}%"));
        _originalityField.SetItems(Enum.GetNames<ReferenceOriginalityPolicy>().Select(value => "Originality: " + Humanize(value)));
        RescanSources();
    }

    public void SetVisible(bool visible)
    {
        _visible = visible;
        _pageField.Visible = visible;
        foreach (ChoiceField field in ScrollableFields()) field.Visible = visible && IsFullyVisible(field.Bounds, _controlViewport);
        if (!visible)
        {
            _draggingControlThumb = false;
            _draggingContentThumb = false;
        }
        if (visible) RescanSources();
    }

    public void Update(ProjectDocument project)
    {
        _project = project;
        ReferenceCompositionBlueprint blueprint = project.ReferenceAnalysis.ActiveBlueprint;
        _trackField.SetItems(blueprint.Instrumentation.Tracks.Select(TrackLabel));
        _sectionField.SetItems(blueprint.Form.Sections.Select(SectionLabel));
        _modeField.SetSelectedIndexSilently((int)blueprint.Generation.Mode);
        _instrumentationField.SetSelectedIndexSilently((int)blueprint.Generation.InstrumentationPolicy);
        _originalityField.SetSelectedIndexSilently((int)blueprint.Generation.OriginalityPolicy);
        ReferenceBlueprintDimension dimension = SelectedDimension();
        int target = (int)Math.Round(blueprint.Generation.GetPreservation(dimension) * 100);
        int index = PreservationValues.Select((value, i) => new { value, i }).OrderBy(item => Math.Abs(item.value - target)).First().i;
        _preservationField.SetSelectedIndexSilently(index);

        ClampContentScroll(project, SelectedPage());
    }

    public void Relayout(int width, int height, int bodyTop)
    {
        int workbenchHeight = Math.Max(260, height - 36 - bodyTop);
        Rectangle workbench = new(12, bodyTop, Math.Max(320, width - 24), workbenchHeight);
        int leftWidth = Math.Clamp(workbench.Width / 4 + 54, 400, 510);
        _controlPanelBounds = new Rectangle(workbench.X + 8, workbench.Y + 8, leftWidth, workbench.Height - 16);
        _contentPanelBounds = new Rectangle(_controlPanelBounds.Right + 10, workbench.Y + 8, workbench.Right - _controlPanelBounds.Right - 18, workbench.Height - 16);

        int left = _controlPanelBounds.X + 8;
        int fieldWidth = Math.Min(Math.Clamp(width / 4 + 10, 360, 470), _controlPanelBounds.Width - 40);
        int pageY = bodyTop + 86;
        _pageField.Bounds = new Rectangle(left, pageY, fieldWidth, 30);
        _pageField.Visible = _visible;

        _controlViewport = new Rectangle(
            left,
            _pageField.Bounds.Bottom + 8,
            fieldWidth,
            Math.Max(54, _controlPanelBounds.Bottom - _pageField.Bounds.Bottom - 18));

        int y = _controlViewport.Y;
        _midiField.Bounds = Field(left, ref y, fieldWidth);
        _blueprintField.Bounds = Field(left, ref y, fieldWidth);
        int half = (fieldWidth - 8) / 2;
        _rescanBounds = new Rectangle(left, y, half, 26);
        _analyzeBounds = new Rectangle(left + half + 8, y, half, 26);
        y += 34;
        _loadBounds = new Rectangle(left, y, half, 26);
        _saveBounds = new Rectangle(left + half + 8, y, half, 26);
        y += 38;
        _modeField.Bounds = Field(left, ref y, fieldWidth);
        _instrumentationField.Bounds = Field(left, ref y, fieldWidth);
        _styleField.Bounds = Field(left, ref y, fieldWidth);
        _originalityField.Bounds = Field(left, ref y, fieldWidth);
        _generateBounds = new Rectangle(left, y, half, 28);
        _radioBounds = new Rectangle(left + half + 8, y, half, 28);
        y += 40;
        _trackField.Bounds = Field(left, ref y, fieldWidth);
        _cycleRoleBounds = new Rectangle(left, y, half, 25);
        _ignoreBounds = new Rectangle(left + half + 8, y, half, 25);
        y += 34;
        _sectionField.Bounds = Field(left, ref y, fieldWidth);
        int quarter = (fieldWidth - 24) / 4;
        _shorterBounds = new Rectangle(left, y, quarter, 24);
        _longerBounds = new Rectangle(left + quarter + 8, y, quarter, 24);
        _splitBounds = new Rectangle(left + (quarter + 8) * 2, y, quarter, 24);
        _mergeBounds = new Rectangle(left + (quarter + 8) * 3, y, quarter, 24);
        y += 34;
        _dimensionField.Bounds = Field(left, ref y, fieldWidth);
        _preservationField.Bounds = new Rectangle(left, y, fieldWidth - 120, 30);
        _applyPreservationBounds = new Rectangle(left + fieldWidth - 112, y, 112, 30);
        y += 40;
        _analyzeCorpusBounds = new Rectangle(left, y, half, 28);
        _exportCorpusStyleBounds = new Rectangle(left + half + 8, y, half, 28);
        y += 28;

        int contentHeight = Math.Max(0, y - _controlViewport.Y);
        _controlMaxScroll = Math.Max(0, contentHeight - _controlViewport.Height);
        _controlScrollOffset = Math.Clamp(_controlScrollOffset, 0, _controlMaxScroll);
        OffsetScrollableControls(-_controlScrollOffset);
        UpdateControlVisibility();
        CalculateControlScrollGeometry();

        _contentTextViewport = new Rectangle(
            _contentPanelBounds.X + 18,
            _contentPanelBounds.Y + 50,
            Math.Max(40, _contentPanelBounds.Width - 54),
            Math.Max(ContentLineHeight, _contentPanelBounds.Height - 62));
        _visibleContentLines = Math.Max(1, _contentTextViewport.Height / ContentLineHeight);
        CalculateContentScrollGeometry();
    }

    public IEnumerable<UiButton> BuildButtons()
    {
        if (!_visible) yield break;
        if (ControlVisible(_rescanBounds)) yield return Button("Rescan files", _rescanBounds, RescanSources);
        if (ControlVisible(_analyzeBounds) && SelectedMidiPath() is string midi) yield return Button("Analyze MIDI", _analyzeBounds, () => _analyzeMidi(midi));
        if (ControlVisible(_loadBounds) && SelectedBlueprintPath() is string path) yield return Button("Load blueprint", _loadBounds, () => _loadBlueprint(path));
        if (ControlVisible(_saveBounds)) yield return Button("Save blueprint", _saveBounds, _saveBlueprint);
        if (ControlVisible(_generateBounds)) yield return Button("Generate descendant", _generateBounds, () => _generate(SelectedMode(), SelectedStyleId()));
        if (ControlVisible(_radioBounds)) yield return Button("Next radio song", _radioBounds, _nextRadio);
        if (SelectedTrack() is ReferenceTrackProfile track)
        {
            if (ControlVisible(_cycleRoleBounds)) yield return Button("Next role", _cycleRoleBounds, () => _cycleTrackRole(track.TrackId, 1));
            if (ControlVisible(_ignoreBounds)) yield return Button(track.Ignored ? "Include track" : "Ignore track", _ignoreBounds, () => _toggleTrackIgnored(track.TrackId));
        }
        if (SelectedSection() is ReferenceSectionProfile section)
        {
            if (ControlVisible(_shorterBounds)) yield return Button("- bars", _shorterBounds, () => _resizeSection(section.Id, -1));
            if (ControlVisible(_longerBounds)) yield return Button("+ bars", _longerBounds, () => _resizeSection(section.Id, 1));
            if (ControlVisible(_splitBounds)) yield return Button("Split", _splitBounds, () => _splitSection(section.Id));
            if (ControlVisible(_mergeBounds)) yield return Button("Merge next", _mergeBounds, () => _mergeSection(section.Id));
        }
        if (ControlVisible(_applyPreservationBounds)) yield return Button("Apply", _applyPreservationBounds, () => _setPreservation(SelectedDimension(), SelectedPreservation()));
        if (SelectedPage() == ReferenceWorkbenchPage.Corpus)
        {
            if (ControlVisible(_analyzeCorpusBounds)) yield return Button("Analyze MIDI folder", _analyzeCorpusBounds, _analyzeCorpus);
            if (ControlVisible(_exportCorpusStyleBounds)) yield return Button("Export style pack", _exportCorpusStyleBounds, _exportCorpusStyle);
        }
    }


    public bool HandleInput(MouseState mouse, MouseState previousMouse, KeyboardState keyboard, KeyboardState previousKeyboard)
    {
        if (!_visible) return false;

        Point point = new(mouse.X, mouse.Y);
        bool leftPressed = mouse.LeftButton == ButtonState.Pressed && previousMouse.LeftButton == ButtonState.Released;
        bool leftReleased = mouse.LeftButton == ButtonState.Released && previousMouse.LeftButton == ButtonState.Pressed;
        int wheelDelta = mouse.ScrollWheelValue - previousMouse.ScrollWheelValue;

        if (_draggingControlThumb)
        {
            if (mouse.LeftButton == ButtonState.Pressed)
                SetControlScrollFromThumb(point.Y - _scrollThumbGrabOffset);
            if (leftReleased) _draggingControlThumb = false;
            return true;
        }

        if (_draggingContentThumb)
        {
            if (mouse.LeftButton == ButtonState.Pressed)
                SetContentScrollFromThumb(point.Y - _scrollThumbGrabOffset);
            if (leftReleased) _draggingContentThumb = false;
            return true;
        }

        if (wheelDelta != 0)
        {
            if (_controlPanelBounds.Contains(point))
            {
                ScrollControls(wheelDelta > 0 ? -ControlWheelStep : ControlWheelStep);
                return true;
            }
            if (_contentPanelBounds.Contains(point))
            {
                ScrollContent(wheelDelta > 0 ? -ContentWheelStep : ContentWheelStep);
                return true;
            }
        }

        bool overControls = _controlPanelBounds.Contains(point);
        bool overContent = _contentPanelBounds.Contains(point);
        if ((overControls || overContent) && Pressed(keyboard, previousKeyboard, Keys.PageUp))
        {
            if (overControls) ScrollControls(-Math.Max(40, _controlViewport.Height - 42));
            else ScrollContent(-Math.Max(1, _visibleContentLines - 2));
            return true;
        }
        if ((overControls || overContent) && Pressed(keyboard, previousKeyboard, Keys.PageDown))
        {
            if (overControls) ScrollControls(Math.Max(40, _controlViewport.Height - 42));
            else ScrollContent(Math.Max(1, _visibleContentLines - 2));
            return true;
        }
        if ((overControls || overContent) && Pressed(keyboard, previousKeyboard, Keys.Home))
        {
            if (overControls) SetControlScroll(0); else SetContentScroll(0);
            return true;
        }
        if ((overControls || overContent) && Pressed(keyboard, previousKeyboard, Keys.End))
        {
            if (overControls) SetControlScroll(_controlMaxScroll); else SetContentScroll(_contentMaxScroll);
            return true;
        }

        if (!leftPressed) return false;

        if (_controlScrollUp.Contains(point)) { ScrollControls(-ControlWheelStep); return true; }
        if (_controlScrollDown.Contains(point)) { ScrollControls(ControlWheelStep); return true; }
        if (_controlScrollThumb.Contains(point) && _controlMaxScroll > 0)
        {
            _draggingControlThumb = true;
            _scrollThumbGrabOffset = point.Y - _controlScrollThumb.Y;
            return true;
        }
        if (_controlScrollTrack.Contains(point) && _controlMaxScroll > 0)
        {
            ScrollControls(point.Y < _controlScrollThumb.Y ? -_controlViewport.Height : _controlViewport.Height);
            return true;
        }

        if (_contentScrollUp.Contains(point)) { ScrollContent(-ContentWheelStep); return true; }
        if (_contentScrollDown.Contains(point)) { ScrollContent(ContentWheelStep); return true; }
        if (_contentScrollThumb.Contains(point) && _contentMaxScroll > 0)
        {
            _draggingContentThumb = true;
            _scrollThumbGrabOffset = point.Y - _contentScrollThumb.Y;
            return true;
        }
        if (_contentScrollTrack.Contains(point) && _contentMaxScroll > 0)
        {
            ScrollContent(point.Y < _contentScrollThumb.Y ? -_visibleContentLines : _visibleContentLines);
            return true;
        }

        return false;
    }

    public void Draw(SpriteBatch batch, Texture2D pixel, BitmapFont font, Rectangle bounds)
    {
        if (!_visible || _project is null) return;
        Fill(batch, pixel, bounds, new Color(12, 16, 23));
        Border(batch, pixel, bounds, new Color(72, 65, 112));
        Fill(batch, pixel, _controlPanelBounds, new Color(20, 22, 34));
        Fill(batch, pixel, _contentPanelBounds, new Color(16, 19, 29));
        Border(batch, pixel, _controlPanelBounds, new Color(76, 70, 120));
        Border(batch, pixel, _contentPanelBounds, new Color(76, 70, 120));
        font.DrawString(batch, "REFERENCE MIDI LAB", new Vector2(_controlPanelBounds.X + 12, _controlPanelBounds.Y + 12), new Color(190, 145, 255), 2);
        font.DrawString(batch, "Analyze musical DNA, edit its blueprint, and generate original descendants.", new Vector2(_controlPanelBounds.X + 12, _controlPanelBounds.Y + 40), new Color(188, 195, 216), 1, 68);
        font.DrawString(batch, "IMPORT AND BLUEPRINT", new Vector2(_controlPanelBounds.X + 12, _controlPanelBounds.Y + 66), new Color(146, 130, 198), 1);

        ReferenceWorkbenchPage page = SelectedPage();
        DrawPage(batch, font, _contentPanelBounds, _project, page);
        DrawScrollBar(batch, pixel, font, _controlScrollBar, _controlScrollUp, _controlScrollDown, _controlScrollTrack, _controlScrollThumb, _controlMaxScroll > 0);
        DrawScrollBar(batch, pixel, font, _contentScrollBar, _contentScrollUp, _contentScrollDown, _contentScrollTrack, _contentScrollThumb, _contentMaxScroll > 0);
    }

    private void DrawPage(SpriteBatch batch, BitmapFont font, Rectangle bounds, ProjectDocument project, ReferenceWorkbenchPage page)
    {
        int x = bounds.X + 18;
        int y = bounds.Y + 16;
        font.DrawString(batch, Humanize(page.ToString()).ToUpperInvariant(), new Vector2(x, y), new Color(194, 153, 255), 2);
        IReadOnlyList<string> lines = LinesForPage(project, page);
        int scroll = _pageScrollOffsets[(int)page];
        DrawLines(batch, font, _contentTextViewport, _contentTextViewport.X, _contentTextViewport.Y, lines, scroll);
    }

    private static IEnumerable<string> Import(ProjectDocument project)
    {
        ReferenceCompositionBlueprint b = project.ReferenceAnalysis.ActiveBlueprint;
        yield return $"Active blueprint: {(b.Id.Length == 0 ? "none" : b.Name)}";
        yield return $"Source: {b.Source.FileName}";
        yield return $"Tracks {b.Source.TrackCount}; notes {b.Source.NoteCount}; bars {b.Form.TotalBars}; PPQ {b.Source.TicksPerQuarterNote}";
        yield return $"Tempo {b.Source.PrimaryTempo:0.0}; meter {b.Source.MeterNumerator}/{b.Source.MeterDenominator}";
        yield return $"Overall confidence: {b.Confidence.Overall:P0}";
        yield return string.Empty;
        yield return "Drop MIDI files in Documents/PlayromaMusic/ReferenceMidi, then click Rescan files.";
        yield return "Analysis is non-destructive: it creates an editable abstract blueprint rather than copying source notes.";
        foreach (string line in b.Observations.Take(18)) yield return "  " + line;
    }

    private static IEnumerable<string> Roles(ProjectDocument project)
    {
        yield return "TRACK                         CH  BANK PROG  ROLE              CONF  RANGE   FLAGS";
        foreach (ReferenceTrackProfile track in project.ReferenceAnalysis.ActiveBlueprint.Instrumentation.Tracks)
            yield return $"{track.TrackName,-28} {track.MidiChannel + 1,2} {track.Bank,4} {track.Program + 1,4}  {track.InferredRole,-17} {track.RoleConfidence,4:P0}  {track.MinimumPitch,3}-{track.MaximumPitch,3} {(track.Ignored ? "IGNORED" : track.UserOverrodeRole ? "EDITED" : string.Empty)}";
    }

    private static IEnumerable<string> Form(ProjectDocument project)
    {
        ReferenceFormProfile form = project.ReferenceAnalysis.ActiveBlueprint.Form;
        yield return $"Total bars {form.TotalBars}; boundary confidence {form.BoundaryConfidence:P0}; repetition confidence {form.RepetitionConfidence:P0}";
        yield return "LABEL  FAMILY         KIND          BARS       ENERGY DENSITY CONF";
        foreach (ReferenceSectionProfile section in form.Sections)
            yield return $"{section.Label,-6} {section.FamilyId,-14} {section.Kind,-12} {section.StartBar + 1,3}-{section.StartBar + section.LengthBars,3}  {section.Energy,5:0.00} {section.Density,6:0.00} {section.BoundaryConfidence,4:P0}";
    }

    private static IEnumerable<string> Harmony(ProjectDocument project)
    {
        ReferenceHarmonyProfile h = project.ReferenceAnalysis.ActiveBlueprint.Harmony;
        yield return $"Key {h.GlobalKeyRoot} {h.GlobalScale}; confidence {h.Confidence:P0}; chromaticism {h.Chromaticism:P0}; changes/bar {h.MeanChangesPerBar:0.00}";
        yield return "BAR BEAT  ROMAN     QUALITY               FUNC         TENSION CONF";
        foreach (ReferenceHarmonicEvent chord in h.Events.Take(80))
            yield return $"{chord.StartBar + 1,3} {chord.StartBeat + 1,4:0.0}  {chord.RomanNumeral,-9} {chord.Quality,-21} {chord.Function,-12} {chord.Tension,6:0.00} {chord.Confidence,4:P0}";
    }

    private static IEnumerable<string> Motifs(ProjectDocument project)
    {
        ReferenceMotifProfile profile = project.ReferenceAnalysis.ActiveBlueprint.Motifs;
        yield return $"Detected motifs {profile.Motifs.Count}; phrase length {profile.MeanPhraseLengthBeats:0.0} beats; confidence {profile.Confidence:P0}";
        foreach (ReferenceMotifPattern motif in profile.Motifs)
        {
            yield return $"{(motif.Enabled ? "*" : " ")} {motif.Name} [{motif.SourceRole}] importance {motif.Importance:0.00} confidence {motif.Confidence:P0} occurrences {motif.Occurrences.Count}";
            yield return $"    intervals [{string.Join(",", motif.Intervals)}] rhythm [{string.Join(",", motif.RhythmUnits)}] contour [{string.Join(",", motif.Contour)}]";
        }
    }

    private static IEnumerable<string> Rhythm(ProjectDocument project)
    {
        ReferenceRhythmProfile r = project.ReferenceAnalysis.ActiveBlueprint.Rhythm;
        yield return $"Steps/bar {r.StepsPerBar}; swing {r.SwingRatio:0.00}; syncopation {r.Syncopation:P0}; notes/beat {r.MeanNotesPerBeat:0.00}; confidence {r.Confidence:P0}";
        foreach (ReferenceRoleGroove groove in r.RoleGrooves)
            yield return $"{groove.Role,-18} density {groove.Density:0.00} sync {groove.Syncopation:0.00}  {string.Join(string.Empty, groove.RepresentativePattern.Select(value => value > 0 ? 'x' : '.'))}";
        yield return "Fill bars: " + string.Join(", ", r.FillBars.Select(value => value + 1));
    }

    private static IEnumerable<string> Arrangement(ProjectDocument project)
    {
        ReferenceArrangementProfile a = project.ReferenceAnalysis.ActiveBlueprint.Arrangement;
        yield return $"Mean active roles {a.MeanActiveRoles:0.00}; section contrast {a.SectionContrast:P0}; confidence {a.Confidence:P0}";
        foreach (ReferenceSectionArrangement section in a.Sections)
        {
            string roles = string.Join(", ", section.Roles.Where(role => role.Active).Select(role => $"{role.Role}:{role.Intensity:0.0}"));
            yield return $"{section.SectionId,-18} density {section.Density:0.00} center {section.RegisterCenter:0} span {section.RegisterSpan:0}  {roles}";
        }
    }

    private static IEnumerable<string> Blueprint(ProjectDocument project)
    {
        ReferenceCompositionBlueprint b = project.ReferenceAnalysis.ActiveBlueprint;
        ReferenceInstrumentationPolicy effectiveInstruments = b.Generation.ResolveInstrumentationPolicy(b.Generation.Mode);
        yield return $"Mode {b.Generation.Mode}; originality {b.Generation.OriginalityPolicy}; target style {(b.Generation.TargetStyleId.Length == 0 ? "automatic" : b.Generation.TargetStyleId)}";
        yield return $"Instrument policy {b.Generation.InstrumentationPolicy} (effective: {effectiveInstruments}); mutate tempo {b.Generation.AllowTempoMutation}; mutate key {b.Generation.AllowKeyMutation}";
        yield return ModeExplanation(b.Generation.Mode);
        yield return InstrumentExplanation(effectiveInstruments);
        yield return string.Empty;
        yield return "PRESERVATION";
        foreach (ReferenceBlueprintDimension dimension in Enum.GetValues<ReferenceBlueprintDimension>())
            yield return $"  {Humanize(dimension.ToString()),-24} {b.Generation.GetPreservation(dimension),5:P0}";
        yield return string.Empty;
        yield return $"Originality thresholds: exact <= {b.Generation.Originality.MaximumExactNoteOverlap:P0}; interval n-grams <= {b.Generation.Originality.MaximumIntervalNGramOverlap:P0}; rhythm <= {b.Generation.Originality.MaximumRhythmNGramOverlap:P0}; contour <= {b.Generation.Originality.MaximumMotifContourSimilarity:P0}";
    }

    private static IEnumerable<string> Descendants(ProjectDocument project)
    {
        yield return "SEED                 MODE              QUALITY NOVEL  STRUCT GROOVE ARRANGE ORIGINAL";
        foreach (ReferenceDescendantEvaluation item in project.ReferenceAnalysis.RecentDescendants.Take(50))
            yield return $"{item.Seed,20} {item.Mode,-17} {item.QualityScore,6:P0} {item.NoveltyScore,5:P0} {item.StructuralMatch,6:P0} {item.GrooveMatch,6:P0} {item.ArrangementMatch,7:P0} {(item.PassedOriginality ? "yes" : "NO")}";
        if (project.ReferenceAnalysis.RecentDescendants.Count == 0) yield return "No descendants generated yet.";
    }

    private static IEnumerable<string> Corpus(ProjectDocument project)
    {
        ReferenceCorpusProfile c = project.ReferenceAnalysis.Corpus;
        yield return $"Corpus: {c.Name}; references {c.BlueprintIds.Count}; clusters {c.Clusters.Count}";
        yield return $"Mean tempo {c.MeanTempo:0.0}; mean bars {c.MeanBars:0.0}; confidence {c.MeanConfidence:P0}";
        foreach (ReferenceCorpusStyleCluster cluster in c.Clusters)
            yield return $"{cluster.Name,-28} references {cluster.BlueprintIds.Count,3} cohesion {cluster.Cohesion:P0} style {cluster.SuggestedStyleId}";
        yield return string.Empty;
        yield return "Analyze MIDI folder learns shared forms, transitions, grooves, roles, tension and style clusters from every MIDI in ReferenceMidi.";
        yield return "Export style pack writes an installable .style.json file to the PlayromaMusic StylePacks folder; reload it from the F4 workbench.";
    }

    private void RescanSources()
    {
        _midiPaths = _listMidi();
        _blueprintPaths = _listBlueprints();
        _midiField.SetItems(_midiPaths.Count == 0 ? ["No MIDI files in ReferenceMidi"] : _midiPaths.Select(path => "MIDI: " + Path.GetFileName(path)));
        _blueprintField.SetItems(_blueprintPaths.Count == 0 ? ["No saved blueprints"] : _blueprintPaths.Select(path => "Blueprint: " + Path.GetFileNameWithoutExtension(path)));
    }

    private IEnumerable<ChoiceField> ScrollableFields()
    {
        yield return _midiField; yield return _blueprintField; yield return _modeField; yield return _instrumentationField; yield return _styleField;
        yield return _trackField; yield return _sectionField; yield return _dimensionField; yield return _preservationField; yield return _originalityField;
    }

    private string? SelectedMidiPath() => _midiPaths.Count == 0 ? null : _midiPaths[Math.Clamp(_midiField.SelectedIndex, 0, _midiPaths.Count - 1)];
    private string? SelectedBlueprintPath() => _blueprintPaths.Count == 0 ? null : _blueprintPaths[Math.Clamp(_blueprintField.SelectedIndex, 0, _blueprintPaths.Count - 1)];
    private ReferenceWorkbenchPage SelectedPage() => (ReferenceWorkbenchPage)Math.Clamp(_pageField.SelectedIndex, 0, Enum.GetValues<ReferenceWorkbenchPage>().Length - 1);
    private ReferenceGenerationMode SelectedMode() => (ReferenceGenerationMode)Math.Clamp(_modeField.SelectedIndex, 0, Enum.GetValues<ReferenceGenerationMode>().Length - 1);
    private string SelectedStyleId() => _styleField.SelectedIndex <= 0 ? string.Empty : _styleField.Items[Math.Clamp(_styleField.SelectedIndex, 0, _styleField.Items.Count - 1)].Replace("Style: ", string.Empty, StringComparison.Ordinal);
    private ReferenceBlueprintDimension SelectedDimension() => (ReferenceBlueprintDimension)Math.Clamp(_dimensionField.SelectedIndex, 0, Enum.GetValues<ReferenceBlueprintDimension>().Length - 1);
    private double SelectedPreservation() => PreservationValues[Math.Clamp(_preservationField.SelectedIndex, 0, PreservationValues.Length - 1)] / 100.0;
    private ReferenceTrackProfile? SelectedTrack() => _project?.ReferenceAnalysis.ActiveBlueprint.Instrumentation.Tracks.ElementAtOrDefault(_trackField.SelectedIndex);
    private ReferenceSectionProfile? SelectedSection() => _project?.ReferenceAnalysis.ActiveBlueprint.Form.Sections.ElementAtOrDefault(_sectionField.SelectedIndex);

    private static Rectangle Field(int left, ref int y, int width) { Rectangle result = new(left, y, width, 30); y += 38; return result; }
    private static string TrackLabel(ReferenceTrackProfile item) => $"{item.TrackName}: {item.InferredRole} {(item.Ignored ? "[ignored]" : string.Empty)}";
    private static string SectionLabel(ReferenceSectionProfile item) => $"{item.Label}: bars {item.StartBar + 1}-{item.StartBar + item.LengthBars} ({item.Kind})";
    private static UiButton Button(string label, Rectangle bounds, Action click) => new() { Label = label, Bounds = bounds, Click = click };

    private static string ModeExplanation(ReferenceGenerationMode mode) => mode switch
    {
        ReferenceGenerationMode.CloseVariation => "Close Variation: keeps form, harmony, groove, arrangement and recognizable motif behavior very near the reference while regenerating the notes.",
        ReferenceGenerationMode.InspiredBy => "Inspired By: keeps the reference's form, ensemble, groove and dramatic arc, but permits clearly new harmony and melodic phrases.",
        ReferenceGenerationMode.StructuralRemix => "Structural Remix: preserves the section map, ensemble and arrangement arc while replacing most harmonic and melodic vocabulary.",
        ReferenceGenerationMode.GenreTranslation => "Genre Translation: preserves the dramatic structure but deliberately applies another style and new orchestration.",
        ReferenceGenerationMode.RadicalDescendant => "Radical Descendant: retains only high-level statistics such as length, energy and density; it is intentionally distant.",
        _ => "Infinite Radio: creates a reproducible stream of related songs with moderate structural resemblance and evolving orchestration."
    };

    private static string InstrumentExplanation(ReferenceInstrumentationPolicy policy) => policy switch
    {
        ReferenceInstrumentationPolicy.PreserveSourcePrograms => "Source MIDI bank/program assignments are copied exactly wherever a compatible role exists.",
        ReferenceInstrumentationPolicy.PreferSourceFamilies => "The ensemble planner favors the source programs' instrument families and timbral tags but may substitute presets.",
        ReferenceInstrumentationPolicy.Reorchestrate => "The orchestration ensemble planner is free to replace the source instruments.",
        _ => "Instrumentation follows the selected descendant mode."
    };

    private static string Humanize(string value) => string.Concat(value.Select((character, index) => index > 0 && char.IsUpper(character) ? " " + character : character.ToString()));
    private static string Truncate(string value, int maximum) => value.Length <= maximum ? value : value[..Math.Max(0, maximum - 3)] + "...";
    private IReadOnlyList<string> LinesForPage(ProjectDocument project, ReferenceWorkbenchPage page) => (page switch
    {
        ReferenceWorkbenchPage.Import => Import(project),
        ReferenceWorkbenchPage.Roles => Roles(project),
        ReferenceWorkbenchPage.Form => Form(project),
        ReferenceWorkbenchPage.Harmony => Harmony(project),
        ReferenceWorkbenchPage.Motifs => Motifs(project),
        ReferenceWorkbenchPage.Rhythm => Rhythm(project),
        ReferenceWorkbenchPage.Arrangement => Arrangement(project),
        ReferenceWorkbenchPage.Blueprint => Blueprint(project),
        ReferenceWorkbenchPage.Descendants => Descendants(project),
        _ => Corpus(project)
    }).ToList();

    private void ClampContentScroll(ProjectDocument project, ReferenceWorkbenchPage page)
    {
        int lineCount = LinesForPage(project, page).Count;
        _contentMaxScroll = Math.Max(0, lineCount - _visibleContentLines);
        int index = (int)page;
        _pageScrollOffsets[index] = Math.Clamp(_pageScrollOffsets[index], 0, _contentMaxScroll);
        CalculateContentScrollGeometry();
    }

    private void ScrollControls(int delta) => SetControlScroll(_controlScrollOffset + delta);

    private void SetControlScroll(int value)
    {
        int clamped = Math.Clamp(value, 0, _controlMaxScroll);
        if (clamped == _controlScrollOffset) return;
        _controlScrollOffset = clamped;
        CalculateControlScrollGeometry();
    }

    private void ScrollContent(int delta)
    {
        ReferenceWorkbenchPage page = SelectedPage();
        SetContentScroll(_pageScrollOffsets[(int)page] + delta);
    }

    private void SetContentScroll(int value)
    {
        ReferenceWorkbenchPage page = SelectedPage();
        _pageScrollOffsets[(int)page] = Math.Clamp(value, 0, _contentMaxScroll);
        CalculateContentScrollGeometry();
    }

    private void OffsetScrollableControls(int offsetY)
    {
        foreach (ChoiceField field in ScrollableFields()) field.Bounds = Offset(field.Bounds, 0, offsetY);
        _rescanBounds = Offset(_rescanBounds, 0, offsetY);
        _analyzeBounds = Offset(_analyzeBounds, 0, offsetY);
        _loadBounds = Offset(_loadBounds, 0, offsetY);
        _saveBounds = Offset(_saveBounds, 0, offsetY);
        _generateBounds = Offset(_generateBounds, 0, offsetY);
        _radioBounds = Offset(_radioBounds, 0, offsetY);
        _cycleRoleBounds = Offset(_cycleRoleBounds, 0, offsetY);
        _ignoreBounds = Offset(_ignoreBounds, 0, offsetY);
        _shorterBounds = Offset(_shorterBounds, 0, offsetY);
        _longerBounds = Offset(_longerBounds, 0, offsetY);
        _splitBounds = Offset(_splitBounds, 0, offsetY);
        _mergeBounds = Offset(_mergeBounds, 0, offsetY);
        _applyPreservationBounds = Offset(_applyPreservationBounds, 0, offsetY);
        _analyzeCorpusBounds = Offset(_analyzeCorpusBounds, 0, offsetY);
        _exportCorpusStyleBounds = Offset(_exportCorpusStyleBounds, 0, offsetY);
    }

    private void UpdateControlVisibility()
    {
        foreach (ChoiceField field in ScrollableFields()) field.Visible = _visible && IsFullyVisible(field.Bounds, _controlViewport);
    }

    private bool ControlVisible(Rectangle bounds) => IsFullyVisible(bounds, _controlViewport);

    private void CalculateControlScrollGeometry()
    {
        _controlScrollBar = new Rectangle(_controlPanelBounds.Right - ScrollBarWidth - 5, _controlViewport.Y, ScrollBarWidth, _controlViewport.Height);
        CalculateScrollGeometry(_controlScrollBar, _controlScrollOffset, _controlMaxScroll, Math.Max(1, _controlViewport.Height), Math.Max(1, _controlViewport.Height + _controlMaxScroll), out _controlScrollUp, out _controlScrollDown, out _controlScrollTrack, out _controlScrollThumb);
    }

    private void CalculateContentScrollGeometry()
    {
        _contentScrollBar = new Rectangle(_contentPanelBounds.Right - ScrollBarWidth - 5, _contentTextViewport.Y, ScrollBarWidth, _contentTextViewport.Height);
        int offset = _pageScrollOffsets[(int)SelectedPage()];
        int totalLines = _visibleContentLines + _contentMaxScroll;
        CalculateScrollGeometry(_contentScrollBar, offset, _contentMaxScroll, _visibleContentLines, Math.Max(_visibleContentLines, totalLines), out _contentScrollUp, out _contentScrollDown, out _contentScrollTrack, out _contentScrollThumb);
    }

    private static void CalculateScrollGeometry(Rectangle bar, int offset, int maximumOffset, int visibleUnits, int totalUnits, out Rectangle up, out Rectangle down, out Rectangle track, out Rectangle thumb)
    {
        up = new Rectangle(bar.X, bar.Y, bar.Width, Math.Min(ScrollButtonHeight, Math.Max(1, bar.Height / 3)));
        down = new Rectangle(bar.X, Math.Max(up.Bottom, bar.Bottom - ScrollButtonHeight), bar.Width, Math.Min(ScrollButtonHeight, Math.Max(1, bar.Height / 3)));
        track = new Rectangle(bar.X + 2, up.Bottom, Math.Max(1, bar.Width - 4), Math.Max(1, down.Y - up.Bottom));
        if (maximumOffset <= 0)
        {
            thumb = track;
            return;
        }
        int thumbHeight = Math.Clamp((int)Math.Round(track.Height * (visibleUnits / (double)Math.Max(1, totalUnits))), 18, track.Height);
        int travel = Math.Max(0, track.Height - thumbHeight);
        int thumbY = track.Y + (int)Math.Round(Math.Clamp(offset, 0, maximumOffset) / (double)maximumOffset * travel);
        thumb = new Rectangle(track.X, thumbY, track.Width, thumbHeight);
    }

    private void SetControlScrollFromThumb(int proposedTop)
    {
        if (_controlMaxScroll <= 0) return;
        int travel = Math.Max(1, _controlScrollTrack.Height - _controlScrollThumb.Height);
        int top = Math.Clamp(proposedTop, _controlScrollTrack.Y, _controlScrollTrack.Bottom - _controlScrollThumb.Height);
        SetControlScroll((int)Math.Round((top - _controlScrollTrack.Y) / (double)travel * _controlMaxScroll));
    }

    private void SetContentScrollFromThumb(int proposedTop)
    {
        if (_contentMaxScroll <= 0) return;
        int travel = Math.Max(1, _contentScrollTrack.Height - _contentScrollThumb.Height);
        int top = Math.Clamp(proposedTop, _contentScrollTrack.Y, _contentScrollTrack.Bottom - _contentScrollThumb.Height);
        SetContentScroll((int)Math.Round((top - _contentScrollTrack.Y) / (double)travel * _contentMaxScroll));
    }

    private static void DrawScrollBar(SpriteBatch batch, Texture2D pixel, BitmapFont font, Rectangle bar, Rectangle up, Rectangle down, Rectangle track, Rectangle thumb, bool enabled)
    {
        if (bar.Width <= 0 || bar.Height <= 0) return;
        Fill(batch, pixel, bar, new Color(12, 15, 22));
        Border(batch, pixel, bar, new Color(63, 70, 94));
        Fill(batch, pixel, up, enabled ? new Color(42, 50, 67) : new Color(27, 30, 40));
        Fill(batch, pixel, down, enabled ? new Color(42, 50, 67) : new Color(27, 30, 40));
        Border(batch, pixel, up, new Color(70, 78, 104));
        Border(batch, pixel, down, new Color(70, 78, 104));
        Fill(batch, pixel, track, new Color(22, 26, 37));
        Fill(batch, pixel, thumb, enabled ? new Color(104, 83, 151) : new Color(46, 47, 61));
        Border(batch, pixel, thumb, enabled ? new Color(192, 145, 255) : new Color(72, 70, 88));
        font.DrawString(batch, "UP", new Vector2(up.X + 3, up.Y + 7), enabled ? new Color(218, 224, 240) : new Color(91, 96, 112), 1, 2);
        font.DrawString(batch, "DN", new Vector2(down.X + 3, down.Y + 7), enabled ? new Color(218, 224, 240) : new Color(91, 96, 112), 1, 2);
    }

    private static Rectangle Offset(Rectangle rectangle, int x, int y) => new(rectangle.X + x, rectangle.Y + y, rectangle.Width, rectangle.Height);
    private static bool IsFullyVisible(Rectangle item, Rectangle viewport) => item.Width > 0 && item.Height > 0 && item.Left >= viewport.Left && item.Right <= viewport.Right && item.Top >= viewport.Top && item.Bottom <= viewport.Bottom;
    private static bool Pressed(KeyboardState current, KeyboardState previous, Keys key) => current.IsKeyDown(key) && previous.IsKeyUp(key);

    private static void DrawLines(SpriteBatch batch, BitmapFont font, Rectangle bounds, int x, int y, IReadOnlyList<string> lines, int scrollOffset)
    {
        int maxLines = Math.Max(1, bounds.Height / ContentLineHeight);
        int maxChars = Math.Max(20, (bounds.Right - x - 4) / 6);
        foreach (string line in lines.Skip(Math.Clamp(scrollOffset, 0, Math.Max(0, lines.Count - 1))).Take(maxLines))
        {
            font.DrawString(batch, Truncate(line, maxChars), new Vector2(x, y), new Color(212, 216, 235), 1, maxChars);
            y += ContentLineHeight;
        }
    }
    private static void Fill(SpriteBatch batch, Texture2D pixel, Rectangle rectangle, Color color) => batch.Draw(pixel, rectangle, color);
    private static void Border(SpriteBatch batch, Texture2D pixel, Rectangle rectangle, Color color)
    {
        batch.Draw(pixel, new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, 1), color);
        batch.Draw(pixel, new Rectangle(rectangle.X, rectangle.Bottom - 1, rectangle.Width, 1), color);
        batch.Draw(pixel, new Rectangle(rectangle.X, rectangle.Y, 1, rectangle.Height), color);
        batch.Draw(pixel, new Rectangle(rectangle.Right - 1, rectangle.Y, 1, rectangle.Height), color);
    }
}

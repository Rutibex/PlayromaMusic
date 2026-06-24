using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.Orchestration;
using PlayromaMusic.Game.Rendering;
using PlayromaMusic.Game.Ui;
using PlayromaMusic.Generators.Orchestration;

namespace PlayromaMusic.Game.Workspaces;

internal enum OrchestrationWorkbenchPage
{
    Overview,
    Genome,
    Ensemble,
    Presets,
    Coverage,
    Traits,
    Locks
}

internal sealed class OrchestrationWorkspace
{
    private readonly Action _newUniverse;
    private readonly Action<RandomizationDomain> _randomize;
    private readonly Action _reorchestrate;
    private readonly Action _rescanCatalog;
    private readonly Action _profileCatalog;
    private readonly Action<OrchestrationRandomizationMode> _setMode;
    private readonly Action<PresetExplorationMode> _setExploration;
    private readonly Action<int> _setSurprise;
    private readonly Action<RandomizationDomain> _toggleDomainLock;
    private readonly Action<string> _toggleFavorite;
    private readonly Action<string> _toggleExcluded;
    private readonly Action<string, PresetAuditionPhraseKind> _auditionPreset;
    private readonly Action<string, int> _cycleFamily;
    private readonly Action<string, string> _toggleTag;
    private readonly ChoiceField _pageField;
    private readonly ChoiceField _modeField;
    private readonly ChoiceField _explorationField;
    private readonly ChoiceField _surpriseField;
    private readonly ChoiceField _lockDomainField;
    private readonly ChoiceField _presetField;
    private readonly ChoiceField _auditionPhraseField;
    private ProjectDocument? _project;
    private bool _visible;

    private Rectangle _toggleLockBounds;
    private Rectangle _newUniverseBounds;
    private Rectangle _reorchestrateBounds;
    private Rectangle _rescanBounds;
    private Rectangle _profileBounds;
    private Rectangle _styleBounds;
    private Rectangle _formBounds;
    private Rectangle _harmonyBounds;
    private Rectangle _rhythmBounds;
    private Rectangle _ensembleBounds;
    private Rectangle _instrumentsBounds;
    private Rectangle _algorithmsBounds;
    private Rectangle _arrangementBounds;
    private Rectangle _performanceBounds;
    private Rectangle _favoriteBounds;
    private Rectangle _excludeBounds;
    private Rectangle _auditionBounds;
    private Rectangle _familyBounds;
    private Rectangle _warmTagBounds;
    private Rectangle _brightTagBounds;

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
    private int _localDiceHeadingY;
    private int _presetCurationHeadingY;
    private int _controlScrollOffset;
    private int _controlMaxScroll;
    private int _contentMaxScroll;
    private int _visibleContentLines = 1;
    private readonly int[] _pageScrollOffsets = new int[Enum.GetValues<OrchestrationWorkbenchPage>().Length];
    private bool _draggingControlThumb;
    private bool _draggingContentThumb;
    private int _scrollThumbGrabOffset;

    private const int ScrollBarWidth = 20;
    private const int ScrollButtonHeight = 20;
    private const int ContentLineHeight = 17;
    private const int ControlWheelStep = 76;
    private const int ContentWheelStep = 3;

    public OrchestrationWorkspace(
        ChoiceMenuController choices,
        Action newUniverse,
        Action<RandomizationDomain> randomize,
        Action reorchestrate,
        Action rescanCatalog,
        Action profileCatalog,
        Action<OrchestrationRandomizationMode> setMode,
        Action<PresetExplorationMode> setExploration,
        Action<int> setSurprise,
        Action<RandomizationDomain> toggleDomainLock,
        Action<string> toggleFavorite,
        Action<string> toggleExcluded,
        Action<string, PresetAuditionPhraseKind> auditionPreset,
        Action<string, int> cycleFamily,
        Action<string, string> toggleTag)
    {
        _newUniverse = newUniverse;
        _randomize = randomize;
        _reorchestrate = reorchestrate;
        _rescanCatalog = rescanCatalog;
        _profileCatalog = profileCatalog;
        _setMode = setMode;
        _setExploration = setExploration;
        _setSurprise = setSurprise;
        _toggleDomainLock = toggleDomainLock;
        _toggleFavorite = toggleFavorite;
        _toggleExcluded = toggleExcluded;
        _auditionPreset = auditionPreset;
        _cycleFamily = cycleFamily;
        _toggleTag = toggleTag;

        _pageField = choices.Create("orchestration.page", _ => { }, 8);
        _modeField = choices.Create("orchestration.mode", index => _setMode((OrchestrationRandomizationMode)index), 8);
        _explorationField = choices.Create("orchestration.exploration", index => _setExploration((PresetExplorationMode)index), 8);
        _surpriseField = choices.Create("orchestration.surprise", index => _setSurprise(SurpriseValues[Math.Clamp(index, 0, SurpriseValues.Length - 1)]), 8);
        _lockDomainField = choices.Create("orchestration.lock-domain", _ => { }, 10);
        _presetField = choices.Create("orchestration.preset", _ => { }, 18);
        _auditionPhraseField = choices.Create("orchestration.audition-phrase", _ => { }, 8);
        _pageField.SetItems(Enum.GetNames<OrchestrationWorkbenchPage>().Select(Humanize));
        _modeField.SetItems(Enum.GetNames<OrchestrationRandomizationMode>().Select(value => "Mode: " + Humanize(value)));
        _explorationField.SetItems(Enum.GetNames<PresetExplorationMode>().Select(value => "Explore: " + Humanize(value)));
        _surpriseField.SetItems(SurpriseValues.Select(value => $"Surprise: {value}%"));
        _lockDomainField.SetItems(LockableDomains.Select(value => "Lock: " + Humanize(value.ToString())));
        _auditionPhraseField.SetItems(Enum.GetNames<PresetAuditionPhraseKind>().Select(value => "Test: " + Humanize(value)));
    }

    private static int[] SurpriseValues { get; } = [0, 10, 20, 30, 40, 50, 60, 75, 90, 100];
    private static RandomizationDomain[] LockableDomains { get; } = Enum.GetValues<RandomizationDomain>()
        .Where(value => value is not RandomizationDomain.Everything)
        .ToArray();

    public void SetVisible(bool visible)
    {
        _visible = visible;
        _pageField.Visible = visible;
        foreach (ChoiceField field in ScrollableFields())
            field.Visible = visible && IsFullyVisible(field.Bounds, _controlViewport);
        if (!visible)
        {
            _draggingControlThumb = false;
            _draggingContentThumb = false;
        }
    }

    public void Update(ProjectDocument project)
    {
        _project = project;
        TotalRandomizationSettings settings = project.Orchestration.Randomization;
        _modeField.SetSelectedIndexSilently((int)settings.Mode);
        _explorationField.SetSelectedIndexSilently((int)settings.Exploration);
        int surpriseIndex = SurpriseValues
            .Select((value, index) => new { value, index })
            .OrderBy(item => Math.Abs(item.value - settings.Surprise))
            .First().index;
        _surpriseField.SetSelectedIndexSilently(surpriseIndex);
        int lockIndex = Math.Clamp(_lockDomainField.SelectedIndex, 0, LockableDomains.Length - 1);
        _lockDomainField.SetItems(LockableDomains.Select(domain =>
            $"{(settings.Locks.IsLocked(domain) ? "LOCKED" : "Unlocked")}: {Humanize(domain.ToString())}"));
        _lockDomainField.SetSelectedIndexSilently(lockIndex);
        InstrumentPresetDescriptor[] presets = project.Orchestration.Catalog.Presets
            .OrderBy(item => item.Bank)
            .ThenBy(item => item.Program)
            .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        _presetField.SetItems(presets.Select(PresetLabel));
        if (presets.Length > 0)
        {
            _presetField.SetSelectedIndexSilently(Math.Clamp(_presetField.SelectedIndex, 0, presets.Length - 1));
        }

        ClampContentScroll(project, SelectedPage());
    }

    public void Relayout(int width, int height, int bodyTop)
    {
        int workbenchHeight = Math.Max(260, height - 36 - bodyTop);
        Rectangle workbench = new(12, bodyTop, Math.Max(320, width - 24), workbenchHeight);
        int leftWidth = Math.Clamp(workbench.Width / 4 + 34, 360, 450);
        _controlPanelBounds = new Rectangle(workbench.X + 8, workbench.Y + 8, leftWidth, workbench.Height - 16);
        _contentPanelBounds = new Rectangle(_controlPanelBounds.Right + 10, workbench.Y + 8, workbench.Right - _controlPanelBounds.Right - 18, workbench.Height - 16);

        int left = _controlPanelBounds.X + 8;
        int fieldWidth = Math.Min(Math.Clamp(width / 4 - 18, 320, 410), _controlPanelBounds.Width - 40);
        int pageY = bodyTop + 90;
        _pageField.Bounds = new Rectangle(left, pageY, fieldWidth, 30);
        _pageField.Visible = _visible;

        _controlViewport = new Rectangle(
            left,
            _pageField.Bounds.Bottom + 8,
            fieldWidth,
            Math.Max(54, _controlPanelBounds.Bottom - _pageField.Bounds.Bottom - 18));

        int y = _controlViewport.Y;
        _modeField.Bounds = Field(left, ref y, fieldWidth);
        _explorationField.Bounds = Field(left, ref y, fieldWidth);
        _surpriseField.Bounds = Field(left, ref y, fieldWidth);
        int lockButtonWidth = 108;
        _lockDomainField.Bounds = new Rectangle(left, y, fieldWidth - lockButtonWidth - 8, 30);
        _toggleLockBounds = new Rectangle(left + fieldWidth - lockButtonWidth, y, lockButtonWidth, 30);
        y += 38;
        _presetField.Bounds = Field(left, ref y, fieldWidth);
        _auditionPhraseField.Bounds = Field(left, ref y, fieldWidth);

        _newUniverseBounds = new Rectangle(left, y + 2, fieldWidth, 30);
        y += 40;
        _reorchestrateBounds = new Rectangle(left, y, fieldWidth, 28);
        y += 36;
        int half = (fieldWidth - 8) / 2;
        _rescanBounds = new Rectangle(left, y, half, 26);
        _profileBounds = new Rectangle(left + half + 8, y, half, 26);
        y += 42;

        _localDiceHeadingY = y;
        y += 22;
        _styleBounds = new Rectangle(left, y, half, 25);
        _formBounds = new Rectangle(left + half + 8, y, half, 25);
        y += 32;
        _harmonyBounds = new Rectangle(left, y, half, 25);
        _rhythmBounds = new Rectangle(left + half + 8, y, half, 25);
        y += 32;
        _ensembleBounds = new Rectangle(left, y, half, 25);
        _instrumentsBounds = new Rectangle(left + half + 8, y, half, 25);
        y += 32;
        _algorithmsBounds = new Rectangle(left, y, half, 25);
        _arrangementBounds = new Rectangle(left + half + 8, y, half, 25);
        y += 32;
        _performanceBounds = new Rectangle(left, y, fieldWidth, 25);
        y += 42;

        _presetCurationHeadingY = y;
        y += 22;
        int third = (fieldWidth - 16) / 3;
        _familyBounds = new Rectangle(left, y, third, 25);
        _warmTagBounds = new Rectangle(left + third + 8, y, third, 25);
        _brightTagBounds = new Rectangle(left + (third + 8) * 2, y, fieldWidth - (third + 8) * 2, 25);
        y += 32;
        _favoriteBounds = new Rectangle(left, y, third, 25);
        _excludeBounds = new Rectangle(left + third + 8, y, third, 25);
        _auditionBounds = new Rectangle(left + (third + 8) * 2, y, fieldWidth - (third + 8) * 2, 25);
        y += 28;

        int contentHeight = Math.Max(0, y - _controlViewport.Y);
        _controlMaxScroll = Math.Max(0, contentHeight - _controlViewport.Height);
        _controlScrollOffset = Math.Clamp(_controlScrollOffset, 0, _controlMaxScroll);
        OffsetScrollableControls(-_controlScrollOffset);
        _localDiceHeadingY -= _controlScrollOffset;
        _presetCurationHeadingY -= _controlScrollOffset;
        UpdateControlVisibility();
        CalculateControlScrollGeometry();

        _contentTextViewport = new Rectangle(
            _contentPanelBounds.X + 18,
            _contentPanelBounds.Y + 50,
            Math.Max(40, _contentPanelBounds.Width - 54),
            Math.Max(ContentLineHeight, _contentPanelBounds.Height - 62));
        _visibleContentLines = Math.Max(1, _contentTextViewport.Height / ContentLineHeight);
        if (_project is not null) ClampContentScroll(_project, SelectedPage());
        else CalculateContentScrollGeometry();
    }

    public IEnumerable<UiButton> BuildButtons()
    {
        if (!_visible || _project is null) yield break;
        RandomizationDomain lockDomain = SelectedLockDomain();
        bool locked = _project.Orchestration.Randomization.Locks.IsLocked(lockDomain);
        if (ControlVisible(_toggleLockBounds)) yield return Button(locked ? "Unlock" : "Lock", _toggleLockBounds, () => _toggleDomainLock(lockDomain));
        if (ControlVisible(_newUniverseBounds)) yield return Button("NEW UNIVERSE", _newUniverseBounds, _newUniverse);
        if (ControlVisible(_reorchestrateBounds)) yield return Button("Rebuild procedural orchestration", _reorchestrateBounds, _reorchestrate);
        if (ControlVisible(_rescanBounds)) yield return Button("Scan SF2 presets", _rescanBounds, _rescanCatalog);
        if (ControlVisible(_profileBounds)) yield return Button("Profile first 32", _profileBounds, _profileCatalog);
        if (ControlVisible(_styleBounds)) yield return Button("Randomize style", _styleBounds, () => _randomize(RandomizationDomain.Style));
        if (ControlVisible(_formBounds)) yield return Button("Randomize form", _formBounds, () => _randomize(RandomizationDomain.Form));
        if (ControlVisible(_harmonyBounds)) yield return Button("Randomize harmony", _harmonyBounds, () => _randomize(RandomizationDomain.Harmony));
        if (ControlVisible(_rhythmBounds)) yield return Button("Randomize rhythm", _rhythmBounds, () => _randomize(RandomizationDomain.Rhythm));
        if (ControlVisible(_ensembleBounds)) yield return Button("Randomize ensemble", _ensembleBounds, () => _randomize(RandomizationDomain.Ensemble));
        if (ControlVisible(_instrumentsBounds)) yield return Button("Randomize instruments", _instrumentsBounds, () => _randomize(RandomizationDomain.Instruments));
        if (ControlVisible(_algorithmsBounds)) yield return Button("Randomize algorithms", _algorithmsBounds, () => _randomize(RandomizationDomain.Algorithms));
        if (ControlVisible(_arrangementBounds)) yield return Button("Randomize arrangement", _arrangementBounds, () => _randomize(RandomizationDomain.Arrangement));
        if (ControlVisible(_performanceBounds)) yield return Button("Randomize performance", _performanceBounds, () => _randomize(RandomizationDomain.Performance));

        InstrumentPresetDescriptor? preset = SelectedPreset();
        if (preset is not null)
        {
            if (ControlVisible(_familyBounds)) yield return Button("Next family", _familyBounds, () => _cycleFamily(preset.Key, 1));
            if (ControlVisible(_warmTagBounds)) yield return Button(preset.Tags.Contains("warm", StringComparer.OrdinalIgnoreCase) ? "Remove warm" : "Tag warm", _warmTagBounds, () => _toggleTag(preset.Key, "warm"));
            if (ControlVisible(_brightTagBounds)) yield return Button(preset.Tags.Contains("bright", StringComparer.OrdinalIgnoreCase) ? "Remove bright" : "Tag bright", _brightTagBounds, () => _toggleTag(preset.Key, "bright"));
            if (ControlVisible(_favoriteBounds)) yield return Button(preset.IsFavorite ? "Unfavorite" : "Favorite", _favoriteBounds, () => _toggleFavorite(preset.Key));
            if (ControlVisible(_excludeBounds)) yield return Button(preset.IsExcluded ? "Enable" : "Exclude", _excludeBounds, () => _toggleExcluded(preset.Key));
            if (ControlVisible(_auditionBounds)) yield return Button("Audition", _auditionBounds, () => _auditionPreset(preset.Key, (PresetAuditionPhraseKind)Math.Clamp(_auditionPhraseField.SelectedIndex, 0, Enum.GetValues<PresetAuditionPhraseKind>().Length - 1)));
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
            if (mouse.LeftButton == ButtonState.Pressed) SetControlScrollFromThumb(point.Y - _scrollThumbGrabOffset);
            if (leftReleased) _draggingControlThumb = false;
            return true;
        }
        if (_draggingContentThumb)
        {
            if (mouse.LeftButton == ButtonState.Pressed) SetContentScrollFromThumb(point.Y - _scrollThumbGrabOffset);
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
        Fill(batch, pixel, bounds, new Color(12, 17, 24));
        Border(batch, pixel, bounds, new Color(55, 76, 96));
        Fill(batch, pixel, _controlPanelBounds, new Color(18, 24, 33));
        Fill(batch, pixel, _contentPanelBounds, new Color(15, 21, 29));
        Border(batch, pixel, _controlPanelBounds, new Color(61, 83, 106));
        Border(batch, pixel, _contentPanelBounds, new Color(61, 83, 106));
        font.DrawString(batch, "PROCEDURAL ORCHESTRATION", new Vector2(_controlPanelBounds.X + 12, _controlPanelBounds.Y + 12), new Color(108, 222, 190), 2);
        font.DrawString(batch, "SoundFont-wide selection, ensemble search, style combinatorics and total randomization.", new Vector2(_controlPanelBounds.X + 12, _controlPanelBounds.Y + 40), new Color(177, 194, 210), 1, 62);
        font.DrawString(batch, "RANDOMIZATION AND CATALOG", new Vector2(_controlPanelBounds.X + 12, _controlPanelBounds.Y + 69), new Color(120, 170, 184), 1);
        if (_localDiceHeadingY >= _controlViewport.Top && _localDiceHeadingY + 14 <= _controlViewport.Bottom)
            font.DrawString(batch, "LOCAL DICE", new Vector2(_controlViewport.X + 4, _localDiceHeadingY), new Color(120, 170, 184), 1);
        if (_presetCurationHeadingY >= _controlViewport.Top && _presetCurationHeadingY + 14 <= _controlViewport.Bottom)
            font.DrawString(batch, "PRESET CURATION", new Vector2(_controlViewport.X + 4, _presetCurationHeadingY), new Color(120, 170, 184), 1);

        OrchestrationWorkbenchPage page = SelectedPage();
        DrawPage(batch, font, _contentPanelBounds, _project, page);
        DrawScrollBar(batch, pixel, font, _controlScrollBar, _controlScrollUp, _controlScrollDown, _controlScrollTrack, _controlScrollThumb, _controlMaxScroll > 0);
        DrawScrollBar(batch, pixel, font, _contentScrollBar, _contentScrollUp, _contentScrollDown, _contentScrollTrack, _contentScrollThumb, _contentMaxScroll > 0);
    }




    private RandomizationDomain SelectedLockDomain() => LockableDomains[
        Math.Clamp(_lockDomainField.SelectedIndex, 0, LockableDomains.Length - 1)];

    private InstrumentPresetDescriptor? SelectedPreset()
    {
        if (_project is null) return null;
        InstrumentPresetDescriptor[] presets = _project.Orchestration.Catalog.Presets
            .OrderBy(item => item.Bank)
            .ThenBy(item => item.Program)
            .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return presets.Length == 0 ? null : presets[Math.Clamp(_presetField.SelectedIndex, 0, presets.Length - 1)];
    }

    private void DrawPage(SpriteBatch batch, BitmapFont font, Rectangle bounds, ProjectDocument project, OrchestrationWorkbenchPage page)
    {
        int x = bounds.X + 18;
        int y = bounds.Y + 16;
        font.DrawString(batch, Humanize(page.ToString()).ToUpperInvariant(), new Vector2(x, y), new Color(111, 222, 190), 2);
        IReadOnlyList<string> lines = LinesForPage(project, page);
        DrawLines(batch, font, _contentTextViewport, _contentTextViewport.X, _contentTextViewport.Y, lines, _pageScrollOffsets[(int)page]);
    }

    private static IEnumerable<string> Overview(ProjectDocument project)
    {
        ProceduralOrchestrationDocument document = project.Orchestration;
        yield return $"Catalog: {document.Catalog.SoundFontName}";
        yield return $"Presets: {document.Catalog.Presets.Count}; enabled: {document.Catalog.EnabledPresetCount}; audio-profiled: {document.Catalog.Presets.Count(item => item.WasAudioProfiled)}";
        yield return $"Mode: {document.Randomization.Mode}; exploration: {document.Randomization.Exploration}; surprise: {document.Randomization.Surprise}%";
        yield return $"Genome: {document.Genome.Id}; archetype: {document.Genome.EnsembleArchetypeId}";
        yield return $"Style sources: {string.Join(", ", document.Genome.SourceStyleIds)}";
        yield return $"Section orchestration plans: {document.SectionPlans.Count}; assignments: {document.SectionPlans.Sum(item => item.Assignments.Count)}";
        yield return $"Current unique presets: {document.LastCoverage.UsedPresetCount}; lifetime usage records: {document.UsageHistory.Count}";
        yield return string.Empty;
        foreach (string diagnostic in document.Diagnostics.Take(18)) yield return "  " + diagnostic;
        foreach (string diagnostic in document.Catalog.Diagnostics.Take(8)) yield return "  catalog: " + diagnostic;
    }

    private static IEnumerable<string> Genome(ProjectDocument project)
    {
        CompositionGenome genome = project.Orchestration.Genome;
        yield return $"ID: {genome.Id}";
        yield return $"Entropy seed: {genome.EntropySeedHex}";
        yield return $"Mode: {genome.Mode}; surprise spent: {genome.SurpriseSpent}";
        yield return $"Structure: {genome.StructuralFamily}";
        yield return $"Harmony: {genome.HarmonicLanguage}";
        yield return $"Rhythm: {genome.RhythmicLanguage}";
        yield return $"Orchestration: {genome.OrchestrationLanguage}";
        yield return $"Emotion: {genome.EmotionalModifier}";
        yield return $"Performance: {genome.PerformanceModifier}";
        yield return $"Ensemble: {genome.EnsembleArchetypeId}";
        yield return string.Empty;
        yield return "TRAITS";
        foreach (string id in genome.TraitIds) yield return "  " + id;
        yield return string.Empty;
        yield return "SURPRISE BUDGET";
        foreach ((string key, int value) in genome.SurpriseCosts.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase)) yield return $"  {key,-28} {value,3}";
    }

    private static IEnumerable<string> Ensemble(ProjectDocument project)
    {
        foreach (SectionOrchestrationPlan section in project.Orchestration.SectionPlans)
        {
            yield return $"{section.SectionId}  energy {section.TargetEnergy:0.00}  score {section.EnsembleScore:0.0}";
            foreach (InstrumentAssignmentPlan item in section.Assignments.Where(item => item.Active))
            {
                yield return $"  {item.RoleId,-13} L{item.LayerIndex} ch {item.MidiChannel + 1,2} bank {item.Bank,4} prog {item.Program + 1,3} {item.PresetName} [{item.Strategy}] score {item.SuitabilityScore:0.0}";
            }
        }
    }

    private static IEnumerable<string> Presets(ProjectDocument project)
    {
        Dictionary<string, PresetUsageRecord> usage = project.Orchestration.UsageHistory
            .Where(item => !string.IsNullOrWhiteSpace(item.PresetKey))
            .GroupBy(item => item.PresetKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(item => item.LastUsedSequence).First(), StringComparer.OrdinalIgnoreCase);
        yield return "BANK PROG FAMILY                 FLAGS       USED  NAME";
        foreach (InstrumentPresetDescriptor preset in project.Orchestration.Catalog.Presets
                     .OrderBy(item => item.Bank).ThenBy(item => item.Program).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase).Take(100))
        {
            string flags = (preset.IsFavorite ? "F" : "-") + (preset.IsExcluded ? "X" : "-") + (preset.WasAudioProfiled ? "P" : "-");
            int uses = usage.GetValueOrDefault(preset.Key)?.UseCount ?? 0;
            yield return $"{preset.Bank,4} {preset.Program + 1,4} {preset.Family,-22} {flags,-6} {uses,5}  {preset.Name}";
        }
        if (project.Orchestration.Catalog.Presets.Count > 100) yield return $"... {project.Orchestration.Catalog.Presets.Count - 100} more presets; use the preset selector or CLI for the full catalog.";
    }

    private static IEnumerable<string> Coverage(ProjectDocument project)
    {
        InstrumentCoverageStatistics stats = project.Orchestration.LastCoverage;
        yield return $"Available presets: {stats.AvailablePresetCount}";
        yield return $"Used in current composition: {stats.UsedPresetCount} ({stats.CoverageRatio:P1})";
        yield return $"Unique presets/song: {stats.MeanUniquePresetsPerSong:0.00}";
        yield return $"Duplicate assignment rate: {stats.DuplicatePresetRate:P1}";
        yield return $"Mean role suitability: {stats.MeanRoleSuitability:0.00}";
        yield return $"Section orchestration contrast: {stats.MeanSectionContrast:0.00}";
        yield return $"Timbral diversity: {stats.MeanTimbralDiversity:0.00}";
        yield return $"Register collision rate: {stats.RegisterCollisionRate:P1}";
        yield return string.Empty;
        yield return "FAMILY USAGE";
        foreach ((InstrumentFamily family, int count) in stats.FamilyUsage.OrderByDescending(item => item.Value)) yield return $"  {family,-24} {count,4}";
        yield return string.Empty;
        yield return $"Never used in history: {stats.NeverUsedPresetKeys.Count}";
        foreach (string key in stats.NeverUsedPresetKeys.Take(12)) yield return "  " + key;
    }

    private static IEnumerable<string> Traits(ProjectDocument project)
    {
        HashSet<string> active = project.Orchestration.Genome.TraitIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        yield return $"Built-in traits: {StyleTraitLibrary.All.Count}; active: {active.Count}";
        yield return $"Ensemble archetypes: {EnsembleArchetypeLibrary.All.Count}";
        yield return string.Empty;
        foreach (StyleTraitDefinition trait in StyleTraitLibrary.All.OrderBy(item => item.Category).ThenBy(item => item.Name))
        {
            yield return $"{(active.Contains(trait.Id) ? "*" : " ")} {trait.Category,-16} {trait.Name,-28} cost {trait.SurpriseCost,2}";
            yield return "    " + trait.Description;
        }
    }


    private static IEnumerable<string> Locks(ProjectDocument project)
    {
        RandomizationLockSettings locks = project.Orchestration.Randomization.Locks;
        yield return "Locked domains are skipped by local dice and lock-aware all-domain variation; dependent musical plans may still be rebuilt.";
        yield return "Local dice for a locked domain are ignored until that domain is unlocked.";
        yield return string.Empty;
        foreach (RandomizationDomain domain in LockableDomains)
            yield return $"  {(locks.IsLocked(domain) ? "LOCKED  " : "unlocked")} {Humanize(domain.ToString())}";
        yield return string.Empty;
        yield return $"Locked total: {locks.GetLockedDomains().Count} / {LockableDomains.Length}";
    }

    private static string PresetLabel(InstrumentPresetDescriptor preset)
    {
        string flags = (preset.IsFavorite ? "★" : string.Empty) + (preset.IsExcluded ? " [OFF]" : string.Empty);
        return $"B{preset.Bank} P{preset.Program + 1}: {preset.Name} ({preset.Family}){flags}";
    }

    private OrchestrationWorkbenchPage SelectedPage() => (OrchestrationWorkbenchPage)Math.Clamp(
        _pageField.SelectedIndex, 0, Enum.GetValues<OrchestrationWorkbenchPage>().Length - 1);

    private IReadOnlyList<string> LinesForPage(ProjectDocument project, OrchestrationWorkbenchPage page) => (page switch
    {
        OrchestrationWorkbenchPage.Overview => Overview(project),
        OrchestrationWorkbenchPage.Genome => Genome(project),
        OrchestrationWorkbenchPage.Ensemble => Ensemble(project),
        OrchestrationWorkbenchPage.Presets => Presets(project),
        OrchestrationWorkbenchPage.Coverage => Coverage(project),
        OrchestrationWorkbenchPage.Traits => Traits(project),
        _ => Locks(project)
    }).ToList();

    private void ClampContentScroll(ProjectDocument project, OrchestrationWorkbenchPage page)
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
        OrchestrationWorkbenchPage page = SelectedPage();
        SetContentScroll(_pageScrollOffsets[(int)page] + delta);
    }

    private void SetContentScroll(int value)
    {
        OrchestrationWorkbenchPage page = SelectedPage();
        _pageScrollOffsets[(int)page] = Math.Clamp(value, 0, _contentMaxScroll);
        CalculateContentScrollGeometry();
    }

    private IEnumerable<ChoiceField> ScrollableFields()
    {
        yield return _modeField;
        yield return _explorationField;
        yield return _surpriseField;
        yield return _lockDomainField;
        yield return _presetField;
        yield return _auditionPhraseField;
    }

    private void OffsetScrollableControls(int offsetY)
    {
        foreach (ChoiceField field in ScrollableFields()) field.Bounds = Offset(field.Bounds, 0, offsetY);
        _toggleLockBounds = Offset(_toggleLockBounds, 0, offsetY);
        _newUniverseBounds = Offset(_newUniverseBounds, 0, offsetY);
        _reorchestrateBounds = Offset(_reorchestrateBounds, 0, offsetY);
        _rescanBounds = Offset(_rescanBounds, 0, offsetY);
        _profileBounds = Offset(_profileBounds, 0, offsetY);
        _styleBounds = Offset(_styleBounds, 0, offsetY);
        _formBounds = Offset(_formBounds, 0, offsetY);
        _harmonyBounds = Offset(_harmonyBounds, 0, offsetY);
        _rhythmBounds = Offset(_rhythmBounds, 0, offsetY);
        _ensembleBounds = Offset(_ensembleBounds, 0, offsetY);
        _instrumentsBounds = Offset(_instrumentsBounds, 0, offsetY);
        _algorithmsBounds = Offset(_algorithmsBounds, 0, offsetY);
        _arrangementBounds = Offset(_arrangementBounds, 0, offsetY);
        _performanceBounds = Offset(_performanceBounds, 0, offsetY);
        _familyBounds = Offset(_familyBounds, 0, offsetY);
        _warmTagBounds = Offset(_warmTagBounds, 0, offsetY);
        _brightTagBounds = Offset(_brightTagBounds, 0, offsetY);
        _favoriteBounds = Offset(_favoriteBounds, 0, offsetY);
        _excludeBounds = Offset(_excludeBounds, 0, offsetY);
        _auditionBounds = Offset(_auditionBounds, 0, offsetY);
    }

    private void UpdateControlVisibility()
    {
        foreach (ChoiceField field in ScrollableFields())
            field.Visible = _visible && IsFullyVisible(field.Bounds, _controlViewport);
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
        Border(batch, pixel, bar, new Color(63, 75, 94));
        Fill(batch, pixel, up, enabled ? new Color(39, 55, 68) : new Color(27, 34, 40));
        Fill(batch, pixel, down, enabled ? new Color(39, 55, 68) : new Color(27, 34, 40));
        Border(batch, pixel, up, new Color(70, 95, 108));
        Border(batch, pixel, down, new Color(70, 95, 108));
        Fill(batch, pixel, track, new Color(20, 28, 34));
        Fill(batch, pixel, thumb, enabled ? new Color(65, 132, 126) : new Color(42, 53, 57));
        Border(batch, pixel, thumb, enabled ? new Color(108, 222, 190) : new Color(66, 79, 82));
        font.DrawString(batch, "UP", new Vector2(up.X + 3, up.Y + 7), enabled ? new Color(218, 230, 232) : new Color(91, 102, 105), 1, 2);
        font.DrawString(batch, "DN", new Vector2(down.X + 3, down.Y + 7), enabled ? new Color(218, 230, 232) : new Color(91, 102, 105), 1, 2);
    }

    private static Rectangle Field(int left, ref int y, int width)
    {
        Rectangle result = new(left, y, width, 30);
        y += 38;
        return result;
    }

    private static Rectangle Offset(Rectangle rectangle, int x, int y) => new(rectangle.X + x, rectangle.Y + y, rectangle.Width, rectangle.Height);
    private static bool IsFullyVisible(Rectangle item, Rectangle viewport) => item.Width > 0 && item.Height > 0 && item.Left >= viewport.Left && item.Right <= viewport.Right && item.Top >= viewport.Top && item.Bottom <= viewport.Bottom;
    private static bool Pressed(KeyboardState current, KeyboardState previous, Keys key) => current.IsKeyDown(key) && previous.IsKeyUp(key);
    private static UiButton Button(string label, Rectangle bounds, Action click) => new() { Label = label, Bounds = bounds, Click = click };
    private static string Humanize(string value) => string.Concat(value.Select((character, index) => index > 0 && char.IsUpper(character) ? " " + character : character.ToString()));
    private static string Truncate(string value, int maximum) => value.Length <= maximum ? value : value[..Math.Max(0, maximum - 3)] + "...";
    private static void DrawLines(SpriteBatch batch, BitmapFont font, Rectangle bounds, int x, int y, IReadOnlyList<string> lines, int scrollOffset)
    {
        int maxLines = Math.Max(1, bounds.Height / ContentLineHeight);
        int maxChars = Math.Max(20, (bounds.Right - x - 4) / 6);
        foreach (string line in lines.Skip(Math.Clamp(scrollOffset, 0, Math.Max(0, lines.Count - 1))).Take(maxLines))
        {
            font.DrawString(batch, Truncate(line, maxChars), new Vector2(x, y), new Color(205, 219, 231), 1, maxChars);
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

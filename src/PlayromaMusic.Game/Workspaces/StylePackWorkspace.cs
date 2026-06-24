using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PlayromaMusic.Core.StylePacks;
using PlayromaMusic.Game.Rendering;
using PlayromaMusic.Game.Ui;
using PlayromaMusic.Generators.StylePacks;
using PlayromaMusic.Generators.Structured;

namespace PlayromaMusic.Game.Workspaces;

internal enum StyleWorkbenchPage
{
    Overview,
    Forms,
    Rhythms,
    Roles,
    Constraints,
    Validation
}

internal sealed class StylePackWorkspace
{
    private readonly Action<string> _applyPack;
    private readonly Action<StyleBlendSettings> _applyHybrid;
    private readonly Action _reload;
    private readonly ChoiceField _packField;
    private readonly ChoiceField _pageField;
    private readonly ChoiceField _secondaryField;
    private readonly ChoiceField _weightField;
    private IReadOnlyList<StylePackDefinition> _packs = Array.Empty<StylePackDefinition>();
    private string _signature = string.Empty;
    private int _selectedPackIndex;
    private int _secondaryPackIndex = 1;
    private int _secondaryWeight = 35;
    private bool _blendForms = true;
    private bool _blendHarmony = true;
    private bool _blendRhythms = true;
    private bool _blendInstruments = true;
    private bool _blendScoring = true;
    private Rectangle _applyPackBounds;
    private Rectangle _applyHybridBounds;
    private Rectangle _reloadBounds;
    private Rectangle _formsBounds;
    private Rectangle _harmonyBounds;
    private Rectangle _rhythmsBounds;
    private Rectangle _instrumentsBounds;
    private Rectangle _scoringBounds;
    private bool _visible;

    public StylePackWorkspace(
        ChoiceMenuController choices,
        Action<string> applyPack,
        Action<StyleBlendSettings> applyHybrid,
        Action reload)
    {
        _applyPack = applyPack;
        _applyHybrid = applyHybrid;
        _reload = reload;
        _packField = choices.Create("stylepacks.primary", index => _selectedPackIndex = index, 12);
        _pageField = choices.Create("stylepacks.page", _ => { }, 8);
        _secondaryField = choices.Create("stylepacks.secondary", index => _secondaryPackIndex = index, 12);
        _weightField = choices.Create("stylepacks.weight", index => _secondaryWeight = index * 5, 12);
        _pageField.SetItems(Enum.GetNames<StyleWorkbenchPage>().Select(Humanize));
        _weightField.SetItems(Enumerable.Range(0, 21).Select(index => $"Secondary influence: {index * 5}%"));
        _weightField.SetSelectedIndexSilently(7);
    }

    public void SetVisible(bool visible)
    {
        _visible = visible;
        _packField.Visible = visible;
        _pageField.Visible = visible;
        _secondaryField.Visible = visible;
        _weightField.Visible = visible;
    }

    public void Relayout(int width, int height, int bodyTop)
    {
        // Keep fields beneath their labels and inside the left workbench panel.
        // The earlier prototype placed the first fields over the workbench title.
        int left = 32;
        int fieldWidth = Math.Clamp(width / 4 - 28, 292, 382);
        _packField.Bounds = new Rectangle(left, bodyTop + 96, fieldWidth, 30);
        _pageField.Bounds = new Rectangle(left, bodyTop + 150, fieldWidth, 30);
        _applyPackBounds = new Rectangle(left, bodyTop + 190, 126, 26);
        _reloadBounds = new Rectangle(left + 134, bodyTop + 190, 126, 26);
        _secondaryField.Bounds = new Rectangle(left, bodyTop + 248, fieldWidth, 30);
        _weightField.Bounds = new Rectangle(left, bodyTop + 302, fieldWidth, 30);
        int half = (fieldWidth - 8) / 2;
        _formsBounds = new Rectangle(left, bodyTop + 360, half, 24);
        _harmonyBounds = new Rectangle(left + half + 8, bodyTop + 360, half, 24);
        _rhythmsBounds = new Rectangle(left, bodyTop + 390, half, 24);
        _instrumentsBounds = new Rectangle(left + half + 8, bodyTop + 390, half, 24);
        _scoringBounds = new Rectangle(left, bodyTop + 420, fieldWidth, 24);
        _applyHybridBounds = new Rectangle(left, bodyTop + 458, fieldWidth, 28);
    }

    public void Update()
    {
        _packs = StructuredStyleLibrary.StylePacks.ConcretePacks;
        string nextSignature = string.Join("|", _packs.Select(pack => $"{pack.Id}:{pack.Version}:{pack.Source}"));
        if (!string.Equals(nextSignature, _signature, StringComparison.Ordinal))
        {
            string? selectedId = SelectedPack?.Id;
            string? secondaryId = SecondaryPack?.Id;
            _signature = nextSignature;
            _packField.SetItems(_packs.Select(pack => $"{DisplayFamily(pack.Family)}: {pack.Name}"));
            _secondaryField.SetItems(_packs.Select(pack => $"{DisplayFamily(pack.Family)}: {pack.Name}"));
            _selectedPackIndex = IndexOf(selectedId, 0);
            _secondaryPackIndex = IndexOf(secondaryId, Math.Min(1, Math.Max(0, _packs.Count - 1)));
            if (_secondaryPackIndex == _selectedPackIndex && _packs.Count > 1)
            {
                _secondaryPackIndex = (_selectedPackIndex + 1) % _packs.Count;
            }
        }
        _packField.SetSelectedIndexSilently(_selectedPackIndex);
        _secondaryField.SetSelectedIndexSilently(_secondaryPackIndex);
        _weightField.SetSelectedIndexSilently(Math.Clamp(_secondaryWeight / 5, 0, 20));
    }

    public IEnumerable<UiButton> BuildButtons()
    {
        if (!_visible) yield break;
        yield return Button("Apply pack", _applyPackBounds, ApplySelectedPack, () => SelectedPack is not null);
        yield return Button("Reload JSON", _reloadBounds, _reload);
        yield return Button(ToggleLabel("Forms", _blendForms), _formsBounds, () => _blendForms = !_blendForms);
        yield return Button(ToggleLabel("Harmony", _blendHarmony), _harmonyBounds, () => _blendHarmony = !_blendHarmony);
        yield return Button(ToggleLabel("Rhythms", _blendRhythms), _rhythmsBounds, () => _blendRhythms = !_blendRhythms);
        yield return Button(ToggleLabel("Instruments", _blendInstruments), _instrumentsBounds, () => _blendInstruments = !_blendInstruments);
        yield return Button(ToggleLabel("Scoring", _blendScoring), _scoringBounds, () => _blendScoring = !_blendScoring);
        yield return Button("Apply hybrid style", _applyHybridBounds, ApplyCurrentHybrid, () => SelectedPack is not null && SecondaryPack is not null && _packs.Count > 1);
    }

    public void Draw(SpriteBatch batch, Texture2D pixel, BitmapFont font, Rectangle bounds)
    {
        if (!_visible) return;
        Fill(batch, pixel, bounds, new Color(13, 17, 24));
        Border(batch, pixel, bounds, new Color(55, 69, 90));

        int leftPanelWidth = Math.Clamp(bounds.Width / 4 + 24, 340, 430);
        Rectangle leftPanel = new(bounds.X + 8, bounds.Y + 8, leftPanelWidth, bounds.Height - 16);
        Rectangle content = new(leftPanel.Right + 10, bounds.Y + 8, bounds.Right - leftPanel.Right - 18, bounds.Height - 16);
        Fill(batch, pixel, leftPanel, new Color(18, 23, 32));
        Border(batch, pixel, leftPanel, new Color(60, 75, 96));
        Fill(batch, pixel, content, new Color(16, 20, 28));
        Border(batch, pixel, content, new Color(60, 75, 96));

        font.DrawString(batch, "STYLE-PACK WORKBENCH", new Vector2(leftPanel.X + 12, leftPanel.Y + 12), new Color(100, 210, 245), 2);
        font.DrawString(batch, "JSON packs are inherited, composed, validated and hot-reloaded.", new Vector2(leftPanel.X + 12, leftPanel.Y + 40), new Color(170, 184, 204), 1, 58);
        font.DrawString(batch, "PRIMARY PACK", new Vector2(leftPanel.X + 12, leftPanel.Y + 76), new Color(120, 160, 190), 1);
        font.DrawString(batch, "WORKBENCH PAGE", new Vector2(leftPanel.X + 12, leftPanel.Y + 130), new Color(120, 160, 190), 1);
        font.DrawString(batch, "HYBRID SECONDARY", new Vector2(leftPanel.X + 12, leftPanel.Y + 228), new Color(120, 160, 190), 1);
        font.DrawString(batch, "BLEND AMOUNT", new Vector2(leftPanel.X + 12, leftPanel.Y + 282), new Color(120, 160, 190), 1);
        font.DrawString(batch, "HYBRID COMPONENTS", new Vector2(leftPanel.X + 12, leftPanel.Y + 336), new Color(120, 160, 190), 1);

        StylePackDefinition? pack = SelectedPack;
        if (pack is null)
        {
            font.DrawString(batch, "No valid concrete style packs are available.", new Vector2(content.X + 18, content.Y + 18), Color.OrangeRed, 1);
            return;
        }

        StyleWorkbenchPage page = (StyleWorkbenchPage)Math.Clamp(_pageField.SelectedIndex, 0, Enum.GetValues<StyleWorkbenchPage>().Length - 1);
        DrawPage(batch, font, content, pack, page);
    }

    private void DrawPage(SpriteBatch batch, BitmapFont font, Rectangle bounds, StylePackDefinition pack, StyleWorkbenchPage page)
    {
        int x = bounds.X + 18;
        int y = bounds.Y + 16;
        font.DrawString(batch, $"{pack.Name.ToUpperInvariant()}  /  {DisplayFamily(pack.Family)}", new Vector2(x, y), new Color(112, 213, 248), 2, 70);
        y += 30;
        font.DrawString(batch, pack.Description, new Vector2(x, y), new Color(210, 220, 234), 1, Math.Max(30, (bounds.Width - 36) / 6));
        y += 32;

        switch (page)
        {
            case StyleWorkbenchPage.Overview:
                DrawOverview(batch, font, bounds, pack, x, y);
                break;
            case StyleWorkbenchPage.Forms:
                DrawForms(batch, font, bounds, pack, x, y);
                break;
            case StyleWorkbenchPage.Rhythms:
                DrawRhythms(batch, font, bounds, pack, x, y);
                break;
            case StyleWorkbenchPage.Roles:
                DrawRoles(batch, font, bounds, pack, x, y);
                break;
            case StyleWorkbenchPage.Constraints:
                DrawConstraints(batch, font, bounds, pack, x, y);
                break;
            case StyleWorkbenchPage.Validation:
                DrawValidation(batch, font, bounds, pack, x, y);
                break;
        }
    }

    private static void DrawOverview(SpriteBatch batch, BitmapFont font, Rectangle bounds, StylePackDefinition pack, int x, int y)
    {
        string[] lines =
        [
            $"Pack ID: {pack.Id}",
            $"Version: {pack.Version}",
            $"Tempo: {pack.MinimumTempo}-{pack.MaximumTempo} BPM",
            $"Meter: {pack.BeatsPerBar}/{pack.BeatUnit}",
            $"Scales: {string.Join(", ", pack.Scales)}",
            $"Candidate search: {pack.CandidateCount} per phrase",
            $"Form grammar: {pack.FormGrammarId}",
            $"Harmony grammar: {pack.HarmonicGrammarId}",
            $"Resolved chain: {string.Join(" -> ", pack.ResolutionChain)}",
            $"Source: {pack.Source}"
        ];
        DrawLines(batch, font, bounds, x, y, lines);
    }

    private static void DrawForms(SpriteBatch batch, BitmapFont font, Rectangle bounds, StylePackDefinition pack, int x, int y)
    {
        List<string> lines = new() { $"FORM LIBRARY ({pack.FormProductions.Count})" };
        for (int index = 0; index < pack.FormProductions.Count; index++)
        {
            lines.Add($"{index + 1,2}. {string.Join("  ", pack.FormProductions[index])}");
        }
        lines.Add(string.Empty);
        lines.Add("TOKENS");
        lines.AddRange(pack.Tokens.Values.OrderBy(token => token.Symbol).Select(token =>
            $"{token.Symbol,-4} {token.Name,-22} {token.Kind,-10} {token.LengthBars,2} bars  energy {token.Energy:0.00}  {token.Treatment}"));
        DrawLines(batch, font, bounds, x, y, lines);
    }

    private static void DrawRhythms(SpriteBatch batch, BitmapFont font, Rectangle bounds, StylePackDefinition pack, int x, int y)
    {
        List<string> lines = new() { $"RHYTHM VOCABULARY ({pack.RhythmVocabulary.Count})" };
        foreach ((string id, bool[] pattern) in pack.RhythmVocabulary.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
        {
            string glyphs = string.Concat(pattern.Select(value => value ? "x" : "."));
            lines.Add($"{id,-24} {glyphs}");
        }
        DrawLines(batch, font, bounds, x, y, lines);
    }

    private static void DrawRoles(SpriteBatch batch, BitmapFont font, Rectangle bounds, StylePackDefinition pack, int x, int y)
    {
        List<string> lines = new() { $"INSTRUMENT / ROLE MAPPINGS ({pack.Roles.Count})" };
        lines.Add("ROLE          TRACK NAME          CH  GM   RANGE    DENSITY  RHYTHM");
        foreach (var role in pack.Roles)
        {
            lines.Add($"{role.Role,-13} {role.Name,-19} {role.MidiChannel + 1,2}  {role.GeneralMidiProgram + 1,3}  {role.MinimumPitch,3}-{role.MaximumPitch,-3}  {role.Density,3}%    {role.RhythmPatternId}");
        }
        DrawLines(batch, font, bounds, x, y, lines);
    }

    private static void DrawConstraints(SpriteBatch batch, BitmapFont font, Rectangle bounds, StylePackDefinition pack, int x, int y)
    {
        StyleConstraintProfile c = pack.Constraints;
        StyleScorerWeights s = pack.Scoring;
        string[] lines =
        [
            "HARD / REPAIR CONSTRAINTS",
            $"Notes per phrase: {c.MinimumNotesPerPhrase}-{c.MaximumNotesPerPhrase}",
            $"Maximum melodic leap: {c.MaximumMelodicLeap} semitones",
            $"Maximum repeated pitch run: {c.MaximumRepeatedPitch}",
            $"Minimum chord-tone ratio: {c.MinimumChordToneRatio:0.00}",
            $"Cadential final tone required: {c.RequireCadentialFinalTone}",
            $"Preferred melodic range: {c.PreferredMinimumRange}-{c.PreferredMaximumRange} semitones",
            $"Maximum density ratio: {c.MaximumDensityRatio:0.00}",
            string.Empty,
            "CANDIDATE SCORER WEIGHTS",
            $"Chord tone {s.ChordTone:0.0}   Stepwise {s.StepwiseMotion:0.0}   Motif {s.MotifFidelity:0.0}",
            $"Closure {s.PhraseClosure:0.0}   Rhythm {s.RhythmBalance:0.0}   Range {s.Range:0.0}",
            $"Leap penalty x{s.LeapPenalty:0.00}   Syncopation {s.Syncopation:0.0}   Repetition control {s.RepetitionControl:0.0}"
        ];
        DrawLines(batch, font, bounds, x, y, lines);
    }

    private static void DrawValidation(SpriteBatch batch, BitmapFont font, Rectangle bounds, StylePackDefinition pack, int x, int y)
    {
        StylePackValidationSummary validation = StructuredStyleLibrary.StylePacks.Validation;
        List<string> lines =
        [
            $"CATALOG: {(validation.IsValid ? "VALID" : "ERRORS")}",
            $"Sources {validation.SourceDocumentCount}  resolved {validation.ResolvedPackCount}  concrete {validation.ConcretePackCount}",
            $"Errors {validation.ErrorCount}  warnings {validation.WarningCount}",
            string.Empty,
            $"DIAGNOSTICS FOR {pack.Id}"
        ];
        StylePackDiagnostic[] actionable = validation.Diagnostics
            .Where(item => item.Severity != StyleDiagnosticSeverity.Information)
            .OrderByDescending(item => item.PackId.Equals(pack.Id, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(item => item.Severity)
            .ThenBy(item => item.PackId, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        lines.AddRange(actionable.Select(item => $"{item.Severity,-11} {item.PackId}: {item.Message}"));
        if (actionable.Length == 0) lines.Add("No errors or warnings were recorded in the catalog.");
        DrawLines(batch, font, bounds, x, y, lines);
    }

    private static void DrawLines(SpriteBatch batch, BitmapFont font, Rectangle bounds, int x, int y, IEnumerable<string> lines)
    {
        int maxLines = Math.Max(1, (bounds.Bottom - y - 12) / 17);
        int maxChars = Math.Max(20, (bounds.Right - x - 14) / 6);
        foreach (string line in lines.Take(maxLines))
        {
            font.DrawString(batch, Truncate(line, maxChars), new Vector2(x, y), new Color(205, 216, 232), 1, maxChars);
            y += 17;
        }
    }

    private void ApplySelectedPack()
    {
        if (SelectedPack is not null) _applyPack(SelectedPack.Id);
    }

    private void ApplyCurrentHybrid()
    {
        if (SelectedPack is null || SecondaryPack is null) return;
        _applyHybrid(new StyleBlendSettings
        {
            Enabled = true,
            PrimaryPackId = SelectedPack.Id,
            SecondaryPackId = SecondaryPack.Id,
            SecondaryWeight = _secondaryWeight,
            BlendForms = _blendForms,
            BlendHarmony = _blendHarmony,
            BlendRhythms = _blendRhythms,
            BlendInstruments = _blendInstruments,
            BlendScoring = _blendScoring
        });
    }

    private StylePackDefinition? SelectedPack => _packs.Count == 0 ? null : _packs[Math.Clamp(_selectedPackIndex, 0, _packs.Count - 1)];
    private StylePackDefinition? SecondaryPack => _packs.Count == 0 ? null : _packs[Math.Clamp(_secondaryPackIndex, 0, _packs.Count - 1)];

    private int IndexOf(string? id, int fallback)
    {
        int index = id is null ? -1 : _packs.ToList().FindIndex(pack => pack.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        return index >= 0 ? index : Math.Clamp(fallback, 0, Math.Max(0, _packs.Count - 1));
    }

    private static UiButton Button(string label, Rectangle bounds, Action click, Func<bool>? enabled = null) => new()
    {
        Label = label,
        Bounds = bounds,
        Click = click,
        Enabled = enabled
    };

    private static string ToggleLabel(string name, bool enabled) => $"{name}: {(enabled ? "ON" : "OFF")}";
    private static string DisplayFamily(StyleFamily family) => family switch
    {
        StyleFamily.Jrpg => "JRPG",
        StyleFamily.RetroConsole => "Retro Console",
        _ => Humanize(family.ToString())
    };
    private static string Humanize(string value) => string.Concat(value.Select((c, i) => i > 0 && char.IsUpper(c) ? " " + c : c.ToString()));
    private static string Truncate(string value, int maximum) => value.Length <= maximum ? value : value[..Math.Max(0, maximum - 3)] + "...";
    private static void Fill(SpriteBatch batch, Texture2D pixel, Rectangle rectangle, Color color) => batch.Draw(pixel, rectangle, color);
    private static void Border(SpriteBatch batch, Texture2D pixel, Rectangle rectangle, Color color)
    {
        batch.Draw(pixel, new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, 1), color);
        batch.Draw(pixel, new Rectangle(rectangle.X, rectangle.Bottom - 1, rectangle.Width, 1), color);
        batch.Draw(pixel, new Rectangle(rectangle.X, rectangle.Y, 1, rectangle.Height), color);
        batch.Draw(pixel, new Rectangle(rectangle.Right - 1, rectangle.Y, 1, rectangle.Height), color);
    }
}

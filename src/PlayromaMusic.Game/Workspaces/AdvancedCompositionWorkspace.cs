using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PlayromaMusic.Core.AdvancedComposition;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Game.Rendering;
using PlayromaMusic.Game.Ui;
using PlayromaMusic.Generators.Extensions;

namespace PlayromaMusic.Game.Workspaces;

internal enum AdvancedWorkbenchPage
{
    Overview,
    Tension,
    Arrangement,
    Motifs,
    Extensions,
    Scripts
}

internal sealed class AdvancedCompositionWorkspace
{
    private readonly Action _optimize;
    private readonly Action _reloadExtensions;
    private readonly Action<string, Action<AdvancedCompositionDocument>> _mutate;
    private readonly ChoiceField _pageField;
    private ProjectDocument? _project;
    private bool _visible;
    private Rectangle _optimizeBounds;
    private Rectangle _reloadBounds;
    private Rectangle _voicingBounds;
    private Rectangle _arrangementBounds;
    private Rectangle _tensionBounds;
    private Rectangle _motifBounds;
    private Rectangle _scriptsBounds;
    private Rectangle _neuralBounds;

    public AdvancedCompositionWorkspace(
        ChoiceMenuController choices,
        Action optimize,
        Action reloadExtensions,
        Action<string, Action<AdvancedCompositionDocument>> mutate)
    {
        _optimize = optimize;
        _reloadExtensions = reloadExtensions;
        _mutate = mutate;
        _pageField = choices.Create("advanced.page", _ => { }, 8);
        _pageField.SetItems(Enum.GetNames<AdvancedWorkbenchPage>().Select(Humanize));
    }

    public void SetVisible(bool visible)
    {
        _visible = visible;
        _pageField.Visible = visible;
    }

    public void Update(ProjectDocument project) => _project = project;

    public void Relayout(int width, int height, int bodyTop)
    {
        int left = 32;
        int fieldWidth = Math.Clamp(width / 4 - 28, 292, 382);
        _pageField.Bounds = new Rectangle(left, bodyTop + 92, fieldWidth, 30);
        _optimizeBounds = new Rectangle(left, bodyTop + 142, fieldWidth, 28);
        _reloadBounds = new Rectangle(left, bodyTop + 178, fieldWidth, 26);
        int half = (fieldWidth - 8) / 2;
        _voicingBounds = new Rectangle(left, bodyTop + 244, half, 25);
        _arrangementBounds = new Rectangle(left + half + 8, bodyTop + 244, half, 25);
        _tensionBounds = new Rectangle(left, bodyTop + 277, half, 25);
        _motifBounds = new Rectangle(left + half + 8, bodyTop + 277, half, 25);
        _scriptsBounds = new Rectangle(left, bodyTop + 310, half, 25);
        _neuralBounds = new Rectangle(left + half + 8, bodyTop + 310, half, 25);
    }

    public IEnumerable<UiButton> BuildButtons()
    {
        if (!_visible || _project is null) yield break;
        AdvancedCompositionDocument advanced = _project.AdvancedComposition;
        yield return Button("Re-run advanced search", _optimizeBounds, _optimize);
        yield return Button("Reload extension DLLs", _reloadBounds, _reloadExtensions);
        yield return Button(Toggle("Voicing", advanced.Voicing.Enabled), _voicingBounds,
            () => Change("Toggle constraint voicing", document => document.Voicing.Enabled = !document.Voicing.Enabled));
        yield return Button(Toggle("Arrangement", advanced.Arrangement.Enabled), _arrangementBounds,
            () => Change("Toggle arrangement search", document => document.Arrangement.Enabled = !document.Arrangement.Enabled));
        yield return Button(Toggle("Tension", advanced.Tension.Enabled), _tensionBounds,
            () => Change("Toggle adaptive tension", document => document.Tension.Enabled = !document.Tension.Enabled));
        yield return Button(Toggle("Motifs", advanced.MotifConstraints.Enabled), _motifBounds,
            () => Change("Toggle long-range motifs", document => document.MotifConstraints.Enabled = !document.MotifConstraints.Enabled));
        yield return Button(Toggle("Scripts", advanced.Extensions.EnableUserScripts), _scriptsBounds,
            () => Change("Toggle user scripts", document => document.Extensions.EnableUserScripts = !document.Extensions.EnableUserScripts));
        yield return Button(Toggle("Neural", advanced.Neural.Enabled), _neuralBounds,
            () => Change("Toggle optional neural adapter", document => document.Neural.Enabled = !document.Neural.Enabled));
    }

    public void Draw(SpriteBatch batch, Texture2D pixel, BitmapFont font, Rectangle bounds)
    {
        if (!_visible || _project is null) return;
        Fill(batch, pixel, bounds, new Color(13, 17, 24));
        Border(batch, pixel, bounds, new Color(55, 69, 90));
        int leftPanelWidth = Math.Clamp(bounds.Width / 4 + 24, 340, 430);
        Rectangle leftPanel = new(bounds.X + 8, bounds.Y + 8, leftPanelWidth, bounds.Height - 16);
        Rectangle content = new(leftPanel.Right + 10, bounds.Y + 8, bounds.Right - leftPanel.Right - 18, bounds.Height - 16);
        Fill(batch, pixel, leftPanel, new Color(18, 23, 32));
        Border(batch, pixel, leftPanel, new Color(60, 75, 96));
        Fill(batch, pixel, content, new Color(16, 20, 28));
        Border(batch, pixel, content, new Color(60, 75, 96));

        font.DrawString(batch, "ADVANCED COMPOSITION", new Vector2(leftPanel.X + 12, leftPanel.Y + 12), new Color(100, 210, 245), 2);
        font.DrawString(batch, "Deterministic solvers, global constraints and extension diagnostics.", new Vector2(leftPanel.X + 12, leftPanel.Y + 40), new Color(170, 184, 204), 1, 58);
        font.DrawString(batch, "WORKBENCH PAGE", new Vector2(leftPanel.X + 12, leftPanel.Y + 72), new Color(120, 160, 190), 1);
        font.DrawString(batch, "ADVANCED ENGINES", new Vector2(leftPanel.X + 12, leftPanel.Y + 220), new Color(120, 160, 190), 1);

        AdvancedWorkbenchPage page = (AdvancedWorkbenchPage)Math.Clamp(_pageField.SelectedIndex, 0, Enum.GetValues<AdvancedWorkbenchPage>().Length - 1);
        DrawPage(batch, font, content, _project, page);
    }

    private static void DrawPage(SpriteBatch batch, BitmapFont font, Rectangle bounds, ProjectDocument project, AdvancedWorkbenchPage page)
    {
        int x = bounds.X + 18;
        int y = bounds.Y + 16;
        font.DrawString(batch, page.ToString().ToUpperInvariant(), new Vector2(x, y), new Color(112, 213, 248), 2);
        y += 34;
        AdvancedCompositionDocument advanced = project.AdvancedComposition;
        IEnumerable<string> lines = page switch
        {
            AdvancedWorkbenchPage.Overview => Overview(project, advanced),
            AdvancedWorkbenchPage.Tension => Tension(advanced),
            AdvancedWorkbenchPage.Arrangement => Arrangement(advanced),
            AdvancedWorkbenchPage.Motifs => Motifs(advanced),
            AdvancedWorkbenchPage.Extensions => Extensions(),
            _ => Scripts(advanced)
        };
        DrawLines(batch, font, bounds, x, y, lines);
    }

    private static IEnumerable<string> Overview(ProjectDocument project, AdvancedCompositionDocument advanced)
    {
        yield return $"Project schema: {project.SchemaVersion}; engine: {project.EngineVersion}";
        yield return $"Constraint voicing: {advanced.Voicing.Enabled} ({advanced.Voicing.VoiceCount} voices, leap <= {advanced.Voicing.MaximumVoiceLeap})";
        yield return $"Evolutionary arrangement: {advanced.Arrangement.Enabled} ({advanced.Arrangement.PopulationSize} x {advanced.Arrangement.Generations})";
        yield return $"Adaptive tension: {advanced.Tension.Enabled} ({advanced.TensionCurve.Count} bar samples)";
        yield return $"Long-range motifs: {advanced.MotifConstraints.Enabled} ({advanced.MotifOccurrences.Count} planned occurrences)";
        yield return $"User scripts: {advanced.Extensions.EnableUserScripts} ({advanced.Scripts.Count} definitions)";
        yield return $"Optional neural adapter: {advanced.Neural.Enabled}; model '{advanced.Neural.ModelId}'";
        yield return $"Arrangement sections: {advanced.ArrangementPlan.Count}";
        yield return $"Diagnostics: {advanced.Diagnostics.Count}";
        foreach (string diagnostic in advanced.Diagnostics.Take(12)) yield return "  " + diagnostic;
    }

    private static IEnumerable<string> Tension(AdvancedCompositionDocument advanced)
    {
        yield return $"Smoothing {advanced.Tension.Smoothing:0.00}; climax position {advanced.Tension.ClimaxPosition:P0}; strength {advanced.Tension.ClimaxStrength:0.00}";
        yield return "BAR   VALUE   SOURCE";
        foreach (TensionPoint point in advanced.TensionCurve.Take(36)) yield return $"{point.Bar + 1,3}   {point.Value,5:0.00}   {point.Source}";
        if (advanced.TensionCurve.Count > 36) yield return $"... {advanced.TensionCurve.Count - 36} more bars";
    }

    private static IEnumerable<string> Arrangement(AdvancedCompositionDocument advanced)
    {
        yield return $"Population {advanced.Arrangement.PopulationSize}; generations {advanced.Arrangement.Generations}; mutation {advanced.Arrangement.MutationRate:P0}; elites {advanced.Arrangement.EliteCount}";
        foreach (ArrangementSectionPlan section in advanced.ArrangementPlan)
        {
            string active = string.Join(", ", section.Roles.Where(role => role.Active).Select(role => $"{role.Role}:{role.Intensity}"));
            yield return $"{section.SectionId,-16} target {section.TargetEnergy:0.00}  {active}";
        }
    }

    private static IEnumerable<string> Motifs(AdvancedCompositionDocument advanced)
    {
        yield return $"Minimum recurrences {advanced.MotifConstraints.MinimumRecurrences}; max gap {advanced.MotifConstraints.MaximumSectionsBetweenRecurrences}; similarity >= {advanced.MotifConstraints.MinimumContourSimilarity:0.00}";
        yield return "SECTION          FAMILY  OCC  TRANSFORMATION       SIM   REQUIRED";
        foreach (MotifOccurrencePlan occurrence in advanced.MotifOccurrences)
            yield return $"{occurrence.SectionId,-16} {occurrence.FamilyId,-6} {occurrence.OccurrenceIndex,3}  {occurrence.Transformation,-20} {occurrence.TargetSimilarity:0.00}  {occurrence.Required}";
    }

    private static IEnumerable<string> Extensions()
    {
        yield return "External assemblies implement IMusicGeneratorPlugin, IStylePackSourcePlugin, or INeuralSequenceModel from PlayromaMusic.Core.";
        yield return "DLLs are discovered from the application, working directory, and Documents/PlayromaMusic/Plugins folders.";
        yield return string.Empty;
        yield return $"GENERATORS ({GeneratorPluginHost.Default.Generators.Count})";
        foreach (var generator in GeneratorPluginHost.Default.Generators)
            yield return $"{generator.Metadata.Id,-30} {generator.Metadata.Name} v{generator.Metadata.Version}";
        yield return string.Empty;
        yield return "DIAGNOSTICS";
        foreach (var diagnostic in GeneratorPluginHost.Default.Diagnostics.Take(28))
            yield return $"{diagnostic.Severity,-11} {diagnostic.PluginId}: {diagnostic.Message}";
        if (GeneratorPluginHost.Default.Diagnostics.Count == 0) yield return "No external plugins found; built-in generation remains active.";
    }

    private static IEnumerable<string> Scripts(AdvancedCompositionDocument advanced)
    {
        yield return "Expressions can use pitch, velocity, duration, index, bar, beat, energy, tension, random, pi and user parameters.";
        yield return "Functions: min, max, clamp, abs, sin, cos, floor, ceil, round, sqrt, pow and if. Comparisons return 1 or 0.";
        yield return string.Empty;
        foreach (ExpressionScriptDefinition script in advanced.Scripts)
        {
            yield return $"{script.Name} [{script.Id}] target={script.TargetRoleId} enabled={script.Enabled}";
            yield return $"  pitch: {script.PitchExpression}";
            yield return $"  velocity: {script.VelocityExpression}";
            yield return $"  duration: {script.DurationExpression}";
            yield return $"  gate: {script.GateExpression}";
        }
        if (advanced.Scripts.Count == 0) yield return "No scripts are attached. Use the CLI script-compose command or edit the project JSON.";
    }

    private void Change(string label, Action<AdvancedCompositionDocument> action) => _mutate(label, action);

    private static UiButton Button(string label, Rectangle bounds, Action click) => new() { Label = label, Bounds = bounds, Click = click };
    private static string Toggle(string label, bool value) => $"{label}: {(value ? "ON" : "OFF")}";
    private static string Humanize(string value) => string.Concat(value.Select((character, index) => index > 0 && char.IsUpper(character) ? " " + character : character.ToString()));
    private static string Truncate(string value, int maximum) => value.Length <= maximum ? value : value[..Math.Max(0, maximum - 3)] + "...";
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
    private static void Fill(SpriteBatch batch, Texture2D pixel, Rectangle rectangle, Color color) => batch.Draw(pixel, rectangle, color);
    private static void Border(SpriteBatch batch, Texture2D pixel, Rectangle rectangle, Color color)
    {
        batch.Draw(pixel, new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, 1), color);
        batch.Draw(pixel, new Rectangle(rectangle.X, rectangle.Bottom - 1, rectangle.Width, 1), color);
        batch.Draw(pixel, new Rectangle(rectangle.X, rectangle.Y, 1, rectangle.Height), color);
        batch.Draw(pixel, new Rectangle(rectangle.Right - 1, rectangle.Y, 1, rectangle.Height), color);
    }
}

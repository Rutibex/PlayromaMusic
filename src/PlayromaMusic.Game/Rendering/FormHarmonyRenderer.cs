using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.StructuredComposition;

namespace PlayromaMusic.Game.Rendering;

internal sealed class FormHarmonyRenderer
{
    private readonly Texture2D _pixel;
    private readonly BitmapFont _font;

    public FormHarmonyRenderer(Texture2D pixel, BitmapFont font)
    {
        _pixel = pixel;
        _font = font;
    }

    public void Draw(SpriteBatch batch, Rectangle bounds, ProjectDocument project)
    {
        DrawRect(batch, bounds, new Color(17, 20, 28));
        DrawBorder(batch, bounds, new Color(80, 91, 116));
        _font.DrawString(batch, "FORM / HARMONY / TENSION", new Vector2(bounds.X + 9, bounds.Y + 8), new Color(110, 205, 255), 1);

        StructuredCompositionDocument composition = project.StructuredComposition;
        if (!composition.Enabled || composition.FormPlan.Count == 0)
        {
            _font.DrawString(batch, "NO STRUCTURED COMPOSITION", new Vector2(bounds.X + 12, bounds.Y + 35), new Color(160, 170, 190), 1);
            return;
        }

        int totalBars = Math.Max(1, composition.FormPlan.Max(section => section.StartBar + section.LengthBars));
        Rectangle formArea = new(bounds.X + 8, bounds.Y + 28, bounds.Width - 16, Math.Max(42, bounds.Height / 2 - 26));
        Rectangle harmonyArea = new(bounds.X + 8, formArea.Bottom + 8, bounds.Width - 16, Math.Max(38, bounds.Bottom - formArea.Bottom - 16));

        foreach (FormSectionPlan section in composition.FormPlan)
        {
            int x = formArea.X + (int)Math.Round(section.StartBar / (double)totalBars * formArea.Width);
            int right = formArea.X + (int)Math.Round((section.StartBar + section.LengthBars) / (double)totalBars * formArea.Width);
            Rectangle bar = new(x, formArea.Y, Math.Max(2, right - x), formArea.Height);
            DrawRect(batch, bar, SectionColor(section.Kind, section.VariationIndex));
            DrawBorder(batch, bar, new Color(113, 128, 154));
            string label = bar.Width >= 44 ? $"{section.Symbol} {section.Name}" : section.Symbol;
            _font.DrawString(batch, label, new Vector2(bar.X + 4, bar.Y + 8), Color.White, 1, Math.Max(1, bar.Width / 6));
            _font.DrawString(batch, section.MotifTreatment.ToString().ToUpperInvariant(), new Vector2(bar.X + 4, bar.Bottom - 15), new Color(210, 221, 238), 1, Math.Max(1, bar.Width / 6));
        }

        foreach (HarmonicEventPlan harmony in composition.HarmonyPlan)
        {
            int x = harmonyArea.X + (int)Math.Round(harmony.StartBar / (double)totalBars * harmonyArea.Width);
            int right = harmonyArea.X + (int)Math.Round((harmony.StartBar + harmony.LengthBars) / (double)totalBars * harmonyArea.Width);
            int tensionHeight = Math.Max(4, (int)Math.Round(harmony.Tension * (harmonyArea.Height - 5)));
            Rectangle bar = new(x, harmonyArea.Bottom - tensionHeight, Math.Max(2, right - x), tensionHeight);
            DrawRect(batch, bar, FunctionColor(harmony.Function));
            if (bar.Width >= 18)
            {
                _font.DrawString(batch, Roman(harmony.ScaleDegree), new Vector2(bar.X + 3, Math.Max(harmonyArea.Y, bar.Y + 3)), Color.White, 1, 5);
            }
            if (harmony.Cadence != CadenceKind.None)
            {
                DrawRect(batch, new Rectangle(bar.Right - 2, harmonyArea.Y, 2, harmonyArea.Height), new Color(255, 200, 105));
            }
        }
    }

    private static string Roman(int degree) => (((degree % 7) + 7) % 7) switch
    {
        0 => "I",
        1 => "II",
        2 => "III",
        3 => "IV",
        4 => "V",
        5 => "VI",
        6 => "VII",
        _ => "?"
    };

    private static Color SectionColor(FormSectionKind kind, int variation) => kind switch
    {
        FormSectionKind.Intro => new Color(61, 82, 105),
        FormSectionKind.Verse => new Color(48 + Math.Min(variation * 8, 30), 99, 134),
        FormSectionKind.Chorus => new Color(71, 126 + Math.Min(variation * 8, 30), 154),
        FormSectionKind.Bridge => new Color(112, 82, 143),
        FormSectionKind.Breakdown => new Color(83, 75, 105),
        FormSectionKind.Solo => new Color(137, 91, 113),
        FormSectionKind.Outro => new Color(58, 70, 87),
        _ => new Color(70, 80, 96)
    };

    private static Color FunctionColor(HarmonicFunction function) => function switch
    {
        HarmonicFunction.Tonic => new Color(75, 155, 126),
        HarmonicFunction.Predominant => new Color(85, 125, 177),
        HarmonicFunction.Dominant => new Color(191, 104, 89),
        HarmonicFunction.Modal => new Color(143, 105, 174),
        _ => new Color(120, 120, 130)
    };

    private void DrawRect(SpriteBatch batch, Rectangle rectangle, Color color) => batch.Draw(_pixel, rectangle, color);

    private void DrawBorder(SpriteBatch batch, Rectangle rectangle, Color color)
    {
        DrawRect(batch, new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, 1), color);
        DrawRect(batch, new Rectangle(rectangle.X, rectangle.Bottom - 1, rectangle.Width, 1), color);
        DrawRect(batch, new Rectangle(rectangle.X, rectangle.Y, 1, rectangle.Height), color);
        DrawRect(batch, new Rectangle(rectangle.Right - 1, rectangle.Y, 1, rectangle.Height), color);
    }
}

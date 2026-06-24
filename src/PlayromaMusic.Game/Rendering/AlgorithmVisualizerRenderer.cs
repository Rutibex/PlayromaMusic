using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PlayromaMusic.Generators.Graphs;

namespace PlayromaMusic.Game.Rendering;

internal sealed class AlgorithmVisualizerRenderer
{
    private readonly Texture2D _pixel;
    private readonly BitmapFont _font;

    public AlgorithmVisualizerRenderer(Texture2D pixel, BitmapFont font)
    {
        _pixel = pixel;
        _font = font;
    }

    public void Draw(SpriteBatch batch, Rectangle bounds, GraphEvaluationResult preview)
    {
        DrawRect(batch, bounds, new Color(17, 20, 28));
        DrawBorder(batch, bounds, new Color(80, 91, 116));
        _font.DrawString(batch, "ALGORITHM SIGNALS", new Vector2(bounds.X + 10, bounds.Y + 8), new Color(110, 205, 255), 1);

        (string Name, double[] Values, Color Color)[] lanes =
        {
            ("SOURCE", ValueGraphEvaluator.Normalize01(preview.Source.Primary), new Color(108, 190, 255)),
            ("PITCH", ValueGraphEvaluator.Normalize01(preview.PitchValues), new Color(177, 132, 255)),
            ("RHYTHM", ValueGraphEvaluator.Normalize01(preview.RhythmValues), new Color(255, 171, 91)),
            ("VELOCITY", ValueGraphEvaluator.Normalize01(preview.VelocityValues), new Color(103, 224, 154)),
            ("CONTROL", ValueGraphEvaluator.Normalize01(preview.ControlValues), new Color(255, 112, 153))
        };

        int top = bounds.Y + 25;
        int laneHeight = Math.Max(24, (bounds.Height - 31) / lanes.Length);
        for (int lane = 0; lane < lanes.Length; lane++)
        {
            Rectangle laneBounds = new(bounds.X + 64, top + (lane * laneHeight), bounds.Width - 74, laneHeight - 3);
            DrawRect(batch, laneBounds, lane % 2 == 0 ? new Color(25, 30, 41) : new Color(21, 26, 36));
            DrawRect(batch, new Rectangle(laneBounds.X, laneBounds.Y + (laneBounds.Height / 2), laneBounds.Width, 1), new Color(48, 56, 74));
            _font.DrawString(batch, lanes[lane].Name, new Vector2(bounds.X + 7, laneBounds.Y + 5), new Color(157, 169, 191), 1, 9);
            DrawSeries(batch, laneBounds, lanes[lane].Values, lanes[lane].Color);
        }
    }

    private void DrawSeries(SpriteBatch batch, Rectangle bounds, IReadOnlyList<double> values, Color color)
    {
        if (values.Count < 2)
        {
            return;
        }

        Point previous = PointFor(bounds, values, 0);
        for (int index = 1; index < values.Count; index++)
        {
            Point current = PointFor(bounds, values, index);
            DrawLine(batch, previous, current, color, 1.5f);
            previous = current;
        }
    }

    private static Point PointFor(Rectangle bounds, IReadOnlyList<double> values, int index)
    {
        double normalized = Math.Clamp(double.IsFinite(values[index]) ? values[index] : 0.5, 0.0, 1.0);
        int x = bounds.X + (int)Math.Round(index / (double)Math.Max(1, values.Count - 1) * (bounds.Width - 1));
        int y = bounds.Bottom - 2 - (int)Math.Round(normalized * Math.Max(1, bounds.Height - 4));
        return new Point(x, y);
    }

    private void DrawLine(SpriteBatch batch, Point start, Point end, Color color, float thickness)
    {
        Vector2 difference = new Vector2(end.X - start.X, end.Y - start.Y);
        float length = difference.Length();
        if (length <= 0.001f)
        {
            return;
        }

        batch.Draw(
            _pixel,
            new Vector2(start.X, start.Y),
            null,
            color,
            (float)Math.Atan2(difference.Y, difference.X),
            Vector2.Zero,
            new Vector2(length, thickness),
            SpriteEffects.None,
            0f);
    }

    private void DrawRect(SpriteBatch batch, Rectangle rectangle, Color color) => batch.Draw(_pixel, rectangle, color);

    private void DrawBorder(SpriteBatch batch, Rectangle rectangle, Color color)
    {
        DrawRect(batch, new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, 1), color);
        DrawRect(batch, new Rectangle(rectangle.X, rectangle.Bottom - 1, rectangle.Width, 1), color);
        DrawRect(batch, new Rectangle(rectangle.X, rectangle.Y, 1, rectangle.Height), color);
        DrawRect(batch, new Rectangle(rectangle.Right - 1, rectangle.Y, 1, rectangle.Height), color);
    }
}

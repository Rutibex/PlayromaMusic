using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PlayromaMusic.Core.GenerationLab;

namespace PlayromaMusic.Game.Rendering;

internal sealed class TransformGraphRenderer
{
    private readonly Texture2D _pixel;
    private readonly BitmapFont _font;

    public TransformGraphRenderer(Texture2D pixel, BitmapFont font)
    {
        _pixel = pixel;
        _font = font;
    }

    public void Draw(SpriteBatch batch, Rectangle bounds, ValueGraphDefinition graph)
    {
        DrawRect(batch, bounds, new Color(17, 20, 28));
        DrawBorder(batch, bounds, new Color(80, 91, 116));
        _font.DrawString(batch, "TRANSFORM + MAPPER GRAPH", new Vector2(bounds.X + 8, bounds.Y + 8), new Color(110, 205, 255), 1);

        Dictionary<string, Rectangle> boxes = new(StringComparer.OrdinalIgnoreCase);
        int boxWidth = Math.Max(74, (bounds.Width - 34) / 2);
        const int boxHeight = 27;
        boxes["source.primary"] = new Rectangle(bounds.X + 8, bounds.Y + 27, boxWidth, boxHeight);
        boxes["source.secondary"] = new Rectangle(bounds.Right - boxWidth - 8, bounds.Y + 27, boxWidth, boxHeight);

        int nodeTop = bounds.Y + 64;
        int rowHeight = 34;
        for (int index = 0; index < graph.Nodes.Count; index++)
        {
            int column = index % 2;
            int row = index / 2;
            int x = column == 0 ? bounds.X + 8 : bounds.Right - boxWidth - 8;
            boxes[graph.Nodes[index].Id] = new Rectangle(x, nodeTop + (row * rowHeight), boxWidth, boxHeight);
        }

        int outputY = bounds.Bottom - 62;
        string[] outputIds = { "PITCH", "RHYTHM", "VELOCITY", "CONTROL" };
        string[] sourceIds =
        {
            graph.PitchOutputNodeId,
            graph.RhythmOutputNodeId,
            graph.VelocityOutputNodeId,
            graph.ControlOutputNodeId
        };
        int outputWidth = Math.Max(50, (bounds.Width - 25) / 4);
        Rectangle[] outputBoxes = new Rectangle[4];
        for (int index = 0; index < outputBoxes.Length; index++)
        {
            outputBoxes[index] = new Rectangle(bounds.X + 5 + (index * (outputWidth + 5)), outputY, outputWidth, 25);
        }

        foreach (ValueTransformNodeDefinition node in graph.Nodes)
        {
            if (boxes.TryGetValue(node.InputNodeId, out Rectangle sourceBox) && boxes.TryGetValue(node.Id, out Rectangle targetBox))
            {
                DrawConnection(batch, sourceBox, targetBox, new Color(70, 89, 121));
            }
        }

        for (int index = 0; index < outputBoxes.Length; index++)
        {
            if (boxes.TryGetValue(sourceIds[index], out Rectangle sourceBox))
            {
                DrawConnection(batch, sourceBox, outputBoxes[index], new Color(94, 123, 164));
            }
        }

        DrawNode(batch, boxes["source.primary"], "SOURCE A", new Color(43, 73, 102));
        DrawNode(batch, boxes["source.secondary"], "SOURCE B", new Color(43, 73, 102));
        foreach (ValueTransformNodeDefinition node in graph.Nodes)
        {
            DrawNode(batch, boxes[node.Id], Truncate(node.Kind.ToString(), 13), new Color(62, 52, 91));
        }

        for (int index = 0; index < outputBoxes.Length; index++)
        {
            DrawNode(batch, outputBoxes[index], outputIds[index], new Color(47, 84, 69));
        }
    }

    private void DrawNode(SpriteBatch batch, Rectangle bounds, string label, Color fill)
    {
        DrawRect(batch, bounds, fill);
        DrawBorder(batch, bounds, new Color(116, 132, 165));
        Point size = _font.Measure(label, 1);
        _font.DrawString(
            batch,
            label,
            new Vector2(bounds.X + Math.Max(3, (bounds.Width - size.X) / 2), bounds.Y + 9),
            new Color(224, 230, 240),
            1,
            14);
    }

    private void DrawConnection(SpriteBatch batch, Rectangle source, Rectangle target, Color color)
    {
        Point start = new(source.Center.X, source.Bottom);
        Point end = new(target.Center.X, target.Y);
        int middle = (start.Y + end.Y) / 2;
        DrawRect(batch, new Rectangle(start.X, Math.Min(start.Y, middle), 1, Math.Max(1, Math.Abs(middle - start.Y))), color);
        DrawRect(batch, new Rectangle(Math.Min(start.X, end.X), middle, Math.Max(1, Math.Abs(end.X - start.X)), 1), color);
        DrawRect(batch, new Rectangle(end.X, Math.Min(middle, end.Y), 1, Math.Max(1, Math.Abs(end.Y - middle))), color);
    }

    private void DrawRect(SpriteBatch batch, Rectangle rectangle, Color color) => batch.Draw(_pixel, rectangle, color);

    private void DrawBorder(SpriteBatch batch, Rectangle rectangle, Color color)
    {
        DrawRect(batch, new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, 1), color);
        DrawRect(batch, new Rectangle(rectangle.X, rectangle.Bottom - 1, rectangle.Width, 1), color);
        DrawRect(batch, new Rectangle(rectangle.X, rectangle.Y, 1, rectangle.Height), color);
        DrawRect(batch, new Rectangle(rectangle.Right - 1, rectangle.Y, 1, rectangle.Height), color);
    }

    private static string Truncate(string value, int maximum) =>
        value.Length <= maximum ? value : value[..Math.Max(0, maximum - 1)] + ".";
}

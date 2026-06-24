using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PlayromaMusic.Core.Model;

namespace PlayromaMusic.Game.Rendering;

internal sealed class MixerRenderer
{
    private readonly Texture2D _pixel;
    private readonly BitmapFont _font;

    public MixerRenderer(Texture2D pixel, BitmapFont font)
    {
        _pixel = pixel;
        _font = font;
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle bounds, ProjectDocument project, int selectedTrackIndex, double masterPeak)
    {
        DrawRect(spriteBatch, bounds, new Color(17, 21, 30));
        DrawBorder(spriteBatch, bounds, new Color(55, 68, 88));
        _font.DrawString(spriteBatch, "MIXER", new Vector2(bounds.X + 10, bounds.Y + 9), new Color(110, 205, 255), 1);

        int trackCount = Math.Max(1, project.Song.Tracks.Count);
        int stripWidth = Math.Clamp((bounds.Width - 24) / (trackCount + 1), 74, 130);
        int x = bounds.X + 12;
        for (int index = 0; index < project.Song.Tracks.Count; index++)
        {
            DrawStrip(spriteBatch, new Rectangle(x, bounds.Y + 30, stripWidth - 8, bounds.Height - 40), project.Song.Tracks[index], index == selectedTrackIndex, null);
            x += stripWidth;
        }

        DrawStrip(spriteBatch, new Rectangle(x, bounds.Y + 30, stripWidth - 8, bounds.Height - 40), null, false, masterPeak);
    }

    private void DrawStrip(SpriteBatch spriteBatch, Rectangle bounds, SongTrack? track, bool selected, double? masterPeak)
    {
        DrawRect(spriteBatch, bounds, selected ? new Color(34, 52, 70) : new Color(25, 30, 40));
        DrawBorder(spriteBatch, bounds, selected ? new Color(95, 185, 225) : new Color(47, 57, 72));
        string name = track?.Name ?? "MASTER";
        _font.DrawString(spriteBatch, name, new Vector2(bounds.X + 5, bounds.Y + 7), new Color(218, 225, 236), 1, Math.Max(6, bounds.Width / 7));

        double volume = track?.Volume ?? Math.Clamp(masterPeak ?? 0, 0, 1);
        int meterHeight = bounds.Height - 54;
        Rectangle meter = new(bounds.X + (bounds.Width / 2) - 9, bounds.Y + 28, 18, meterHeight);
        DrawRect(spriteBatch, meter, new Color(10, 13, 18));
        int fill = (int)Math.Round(Math.Clamp(volume / 1.5, 0, 1) * meter.Height);
        DrawRect(spriteBatch, new Rectangle(meter.X + 2, meter.Bottom - fill, meter.Width - 4, fill), new Color(83, 170, 124));
        DrawBorder(spriteBatch, meter, new Color(64, 75, 91));

        string flags = track is null ? $"PK {(masterPeak ?? 0):0.00}" : $"{(track.Muted ? "M" : "-")}{(track.Solo ? "S" : "-")} P{track.Pan:+0.0;-0.0;0.0}";
        _font.DrawString(spriteBatch, flags, new Vector2(bounds.X + 5, bounds.Bottom - 18), new Color(150, 163, 184), 1, Math.Max(6, bounds.Width / 7));
    }

    private void DrawRect(SpriteBatch spriteBatch, Rectangle rectangle, Color color) => spriteBatch.Draw(_pixel, rectangle, color);

    private void DrawBorder(SpriteBatch spriteBatch, Rectangle rectangle, Color color)
    {
        DrawRect(spriteBatch, new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, 1), color);
        DrawRect(spriteBatch, new Rectangle(rectangle.X, rectangle.Bottom - 1, rectangle.Width, 1), color);
        DrawRect(spriteBatch, new Rectangle(rectangle.X, rectangle.Y, 1, rectangle.Height), color);
        DrawRect(spriteBatch, new Rectangle(rectangle.Right - 1, rectangle.Y, 1, rectangle.Height), color);
    }
}

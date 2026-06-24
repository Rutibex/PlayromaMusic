using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PlayromaMusic.Core.Model;

namespace PlayromaMusic.Game.Rendering;

internal sealed class TimelineRenderer
{
    private readonly Texture2D _pixel;
    private readonly BitmapFont _font;

    public TimelineRenderer(Texture2D pixel, BitmapFont font)
    {
        _pixel = pixel;
        _font = font;
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle bounds, ProjectDocument project, int selectedTrackIndex, long playheadTick)
    {
        DrawRect(spriteBatch, bounds, new Color(17, 21, 30));
        DrawBorder(spriteBatch, bounds, new Color(55, 68, 88));
        _font.DrawString(spriteBatch, "ARRANGEMENT TIMELINE", new Vector2(bounds.X + 10, bounds.Y + 9), new Color(110, 205, 255), 1);

        const int labelWidth = 150;
        const int headerHeight = 50;
        Rectangle content = new(bounds.X + labelWidth, bounds.Y + headerHeight, bounds.Width - labelWidth - 8, bounds.Height - headerHeight - 8);
        long lengthTicks = Math.Max(1, project.Song.LengthTicks);
        int trackCount = Math.Max(1, project.Song.Tracks.Count);
        int rowHeight = Math.Max(30, content.Height / trackCount);

        foreach (SongSection section in project.Song.Sections)
        {
            int x = content.X + (int)Math.Round(section.StartTick / (double)lengthTicks * content.Width);
            int width = Math.Max(2, (int)Math.Round(section.LengthTicks / (double)lengthTicks * content.Width));
            Color color = section.Energy switch
            {
                < 0.35 => new Color(40, 54, 77),
                < 0.7 => new Color(48, 72, 92),
                _ => new Color(65, 77, 102)
            };
            DrawRect(spriteBatch, new Rectangle(x, bounds.Y + 28, width, 18), color);
            _font.DrawString(spriteBatch, section.Name, new Vector2(x + 3, bounds.Y + 32), new Color(210, 220, 235), 1, Math.Max(2, width / 7));
        }

        for (int index = 0; index < project.Song.Tracks.Count; index++)
        {
            SongTrack track = project.Song.Tracks[index];
            int y = content.Y + (index * rowHeight);
            Rectangle row = new(bounds.X + 4, y, bounds.Width - 8, rowHeight - 2);
            DrawRect(spriteBatch, row, index == selectedTrackIndex ? new Color(31, 49, 67) : new Color(23, 28, 38));
            DrawBorder(spriteBatch, row, index == selectedTrackIndex ? new Color(95, 185, 225) : new Color(44, 52, 68));
            string flags = $"{(track.Muted ? "M" : "-")}{(track.Solo ? "S" : "-")}";
            _font.DrawString(spriteBatch, $"{flags} {track.Name}", new Vector2(bounds.X + 10, y + 9), new Color(210, 220, 233), 1, 20);

            foreach (SongClip clip in track.Clips)
            {
                int clipX = content.X + (int)Math.Round(clip.StartTick / (double)lengthTicks * content.Width);
                int clipWidth = Math.Max(4, (int)Math.Round(clip.LengthTicks / (double)lengthTicks * content.Width));
                Rectangle clipBounds = new(clipX, y + 5, clipWidth, Math.Max(12, rowHeight - 12));
                Color clipColor = track.IsPercussion ? new Color(119, 73, 64) : RoleColor(track.Role);
                DrawRect(spriteBatch, clipBounds, clipColor);
                DrawBorder(spriteBatch, clipBounds, new Color(170, 185, 205));
                if (clipWidth > 45)
                {
                    _font.DrawString(spriteBatch, clip.Name, new Vector2(clipX + 4, y + 10), Color.White, 1, Math.Max(3, clipWidth / 7));
                }
            }
        }

        int playheadX = content.X + (int)Math.Round(Math.Clamp(playheadTick, 0, lengthTicks) / (double)lengthTicks * content.Width);
        DrawRect(spriteBatch, new Rectangle(playheadX, bounds.Y + 25, 2, bounds.Height - 31), new Color(255, 199, 95));
    }

    private static Color RoleColor(TrackRole role) => role switch
    {
        TrackRole.Lead => new Color(61, 113, 157),
        TrackRole.Bass => new Color(83, 112, 75),
        TrackRole.Chords or TrackRole.Harmony => new Color(104, 78, 137),
        TrackRole.Arpeggio => new Color(57, 126, 121),
        TrackRole.Drums => new Color(119, 73, 64),
        _ => new Color(72, 89, 113)
    };

    private void DrawRect(SpriteBatch spriteBatch, Rectangle rectangle, Color color) => spriteBatch.Draw(_pixel, rectangle, color);

    private void DrawBorder(SpriteBatch spriteBatch, Rectangle rectangle, Color color)
    {
        DrawRect(spriteBatch, new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, 1), color);
        DrawRect(spriteBatch, new Rectangle(rectangle.X, rectangle.Bottom - 1, rectangle.Width, 1), color);
        DrawRect(spriteBatch, new Rectangle(rectangle.X, rectangle.Y, 1, rectangle.Height), color);
        DrawRect(spriteBatch, new Rectangle(rectangle.Right - 1, rectangle.Y, 1, rectangle.Height), color);
    }
}

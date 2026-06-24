using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.MusicTheory;

namespace PlayromaMusic.Game.Rendering;

internal sealed class PianoRollRenderer
{
    private readonly Texture2D _pixel;
    private readonly BitmapFont _font;

    public PianoRollRenderer(Texture2D pixel, BitmapFont font)
    {
        _pixel = pixel;
        _font = font;
    }

    public void Draw(SpriteBatch batch, Rectangle bounds, ProjectDocument project, SongTrack track, string? selectedNoteId = null)
    {
        DrawRect(batch, bounds, new Color(17, 20, 28));
        const int labelWidth = 58;
        bool hasControls = track.ControlChangeCount > 0;
        int controlHeight = hasControls ? 54 : 0;
        Rectangle noteBounds = new(bounds.X, bounds.Y, bounds.Width, Math.Max(80, bounds.Height - controlHeight));
        Rectangle grid = new(noteBounds.X + labelWidth, noteBounds.Y, Math.Max(1, noteBounds.Width - labelWidth), noteBounds.Height);
        int minPitch = track.IsPercussion ? 35 : 28;
        int maxPitch = track.IsPercussion ? 59 : 100;
        int rows = maxPitch - minPitch + 1;
        float rowHeight = grid.Height / (float)rows;
        long length = Math.Max(1, project.Song.LengthTicks);

        for (int pitch = minPitch; pitch <= maxPitch; pitch++)
        {
            int row = maxPitch - pitch;
            int y = grid.Y + (int)(row * rowHeight);
            bool blackKey = (pitch % 12) is 1 or 3 or 6 or 8 or 10;
            Color background = blackKey ? new Color(24, 28, 38) : new Color(31, 35, 46);
            DrawRect(batch, new Rectangle(grid.X, y, grid.Width, Math.Max(1, (int)Math.Ceiling(rowHeight))), background);
            if (pitch % 12 == 0 || track.IsPercussion)
            {
                string label = track.IsPercussion ? DrumName(pitch) : PitchClassUtilities.GetMidiNoteName(pitch);
                _font.DrawString(batch, label, new Vector2(bounds.X + 4, y + 1), new Color(160, 170, 190), 1, 9);
            }
        }

        int meterNumerator = project.Song.MeterMap.FirstOrDefault()?.Numerator ?? 4;
        int meterDenominator = project.Song.MeterMap.FirstOrDefault()?.Denominator ?? 4;
        long beatTicks = project.Song.TicksPerQuarterNote * 4L / meterDenominator;
        long barTicks = beatTicks * meterNumerator;

        for (long tick = 0; tick <= length; tick += beatTicks)
        {
            int x = grid.X + (int)Math.Round(tick / (double)length * grid.Width);
            bool bar = tick % barTicks == 0;
            DrawRect(batch, new Rectangle(x, grid.Y, bar ? 2 : 1, grid.Height),
                bar ? new Color(85, 93, 115) : new Color(48, 54, 70));
            if (bar && tick < length)
            {
                _font.DrawString(batch, ((tick / barTicks) + 1).ToString(), new Vector2(x + 3, grid.Y + 2), new Color(160, 170, 190), 1);
            }
        }

        Color noteColor = TrackColor(track.Role);
        foreach (SongClip clip in track.Clips)
        {
            foreach (NoteEvent note in clip.Notes)
            {
                if (note.Pitch < minPitch || note.Pitch > maxPitch)
                {
                    continue;
                }

                long absoluteStart = clip.StartTick + note.StartTick;
                int x = grid.X + (int)Math.Round(absoluteStart / (double)length * grid.Width);
                int width = Math.Max(2, (int)Math.Round(note.DurationTicks / (double)length * grid.Width));
                int row = maxPitch - note.Pitch;
                int y = grid.Y + (int)(row * rowHeight) + 1;
                int height = Math.Max(2, (int)Math.Ceiling(rowHeight) - 2);
                Color velocityTint = Color.Lerp(new Color(70, 76, 92), noteColor, note.Velocity / 127f);
                DrawRect(batch, new Rectangle(x, y, width, height), velocityTint);
                Rectangle noteRectangle = new(x, y, width, height);
                DrawBorder(batch, noteRectangle, noteColor);
                if (string.Equals(note.Id, selectedNoteId, StringComparison.Ordinal))
                {
                    Rectangle selection = new(noteRectangle.X - 1, noteRectangle.Y - 1, noteRectangle.Width + 2, noteRectangle.Height + 2);
                    DrawBorder(batch, selection, new Color(255, 235, 145));
                }
            }
        }

        if (hasControls)
        {
            Rectangle controlBounds = new(bounds.X + labelWidth, noteBounds.Bottom, bounds.Width - labelWidth, controlHeight);
            DrawRect(batch, new Rectangle(bounds.X, noteBounds.Bottom, labelWidth, controlHeight), new Color(21, 25, 34));
            DrawRect(batch, controlBounds, new Color(22, 27, 37));
            DrawBorder(batch, controlBounds, new Color(71, 82, 105));
            _font.DrawString(batch, "CC", new Vector2(bounds.X + 8, noteBounds.Bottom + 8), new Color(255, 112, 153), 1);
            DrawControlChanges(batch, controlBounds, project, track);
        }

        _font.DrawString(batch, "LEFT: SELECT/DRAG OR ADD  RIGHT: DELETE  WHEEL: VELOCITY",
            new Vector2(bounds.X + 64, bounds.Bottom - (hasControls ? controlHeight + 14 : 14)),
            new Color(104, 116, 138), 1, 74);
        DrawBorder(batch, bounds, new Color(91, 102, 126));
    }

    private void DrawControlChanges(SpriteBatch batch, Rectangle bounds, ProjectDocument project, SongTrack track)
    {
        List<AbsoluteControlChange> controls = project.Song.EnumerateControlChanges()
            .Where(item => ReferenceEquals(item.Track, track))
            .OrderBy(item => item.AbsoluteStartTick)
            .ToList();
        if (controls.Count == 0)
        {
            return;
        }

        long length = Math.Max(1, project.Song.LengthTicks);
        Point? previous = null;
        foreach (AbsoluteControlChange control in controls)
        {
            int x = bounds.X + (int)Math.Round(control.AbsoluteStartTick / (double)length * (bounds.Width - 1));
            int y = bounds.Bottom - 3 - (int)Math.Round(control.ControlChange.Value / 127.0 * (bounds.Height - 6));
            Point current = new(x, y);
            if (previous is Point point)
            {
                DrawLine(batch, point, current, new Color(255, 112, 153));
            }

            DrawRect(batch, new Rectangle(x - 1, y - 1, 3, 3), new Color(255, 180, 205));
            previous = current;
        }
    }

    private void DrawLine(SpriteBatch batch, Point start, Point end, Color color)
    {
        Vector2 difference = new Vector2(end.X - start.X, end.Y - start.Y);
        float length = difference.Length();
        if (length <= 0.001f)
        {
            return;
        }

        batch.Draw(_pixel, new Vector2(start.X, start.Y), null, color,
            (float)Math.Atan2(difference.Y, difference.X), Vector2.Zero,
            new Vector2(length, 1f), SpriteEffects.None, 0f);
    }

    private void DrawRect(SpriteBatch batch, Rectangle rectangle, Color color) => batch.Draw(_pixel, rectangle, color);

    private void DrawBorder(SpriteBatch batch, Rectangle rectangle, Color color)
    {
        DrawRect(batch, new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, 1), color);
        DrawRect(batch, new Rectangle(rectangle.X, rectangle.Bottom - 1, rectangle.Width, 1), color);
        DrawRect(batch, new Rectangle(rectangle.X, rectangle.Y, 1, rectangle.Height), color);
        DrawRect(batch, new Rectangle(rectangle.Right - 1, rectangle.Y, 1, rectangle.Height), color);
    }

    private static Color TrackColor(TrackRole role) => role switch
    {
        TrackRole.Lead => new Color(94, 203, 255),
        TrackRole.Harmony => new Color(176, 128, 255),
        TrackRole.Chords => new Color(176, 128, 255),
        TrackRole.Arpeggio => new Color(255, 112, 153),
        TrackRole.Bass => new Color(102, 224, 154),
        TrackRole.Drums => new Color(255, 166, 88),
        TrackRole.CounterMelody => new Color(255, 112, 153),
        TrackRole.Texture => new Color(210, 194, 105),
        _ => new Color(220, 220, 220)
    };

    private static string DrumName(int pitch) => pitch switch
    {
        36 => "KICK",
        38 => "SNARE",
        42 => "HAT",
        45 => "TOM1",
        46 => "OPEN",
        47 => "TOM2",
        48 => "TOM3",
        49 => "CRASH",
        51 => "RIDE",
        _ => pitch.ToString()
    };
}

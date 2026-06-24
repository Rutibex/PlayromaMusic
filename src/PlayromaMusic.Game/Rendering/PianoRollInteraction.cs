using Microsoft.Xna.Framework;
using PlayromaMusic.Core.Model;

namespace PlayromaMusic.Game.Rendering;

internal readonly record struct PianoRollNoteHit(SongClip Clip, NoteEvent Note, Rectangle Bounds);

internal static class PianoRollInteraction
{
    private const int LabelWidth = 58;
    private const int ControlHeight = 54;

    public static Rectangle GetNoteGrid(Rectangle bounds, SongTrack track)
    {
        int controlHeight = track.ControlChangeCount > 0 ? ControlHeight : 0;
        Rectangle noteBounds = new(bounds.X, bounds.Y, bounds.Width, Math.Max(80, bounds.Height - controlHeight));
        return new Rectangle(noteBounds.X + LabelWidth, noteBounds.Y, Math.Max(1, noteBounds.Width - LabelWidth), noteBounds.Height);
    }

    public static bool TryHitNote(
        Rectangle bounds,
        ProjectDocument project,
        SongTrack track,
        Point point,
        out PianoRollNoteHit hit)
    {
        Rectangle grid = GetNoteGrid(bounds, track);
        if (!grid.Contains(point))
        {
            hit = default;
            return false;
        }

        foreach (PianoRollNoteHit candidate in EnumerateNoteBounds(bounds, project, track).Reverse())
        {
            if (candidate.Bounds.Contains(point))
            {
                hit = candidate;
                return true;
            }
        }

        hit = default;
        return false;
    }

    public static IEnumerable<PianoRollNoteHit> EnumerateNoteBounds(
        Rectangle bounds,
        ProjectDocument project,
        SongTrack track)
    {
        Rectangle grid = GetNoteGrid(bounds, track);
        int minPitch = track.IsPercussion ? 35 : 28;
        int maxPitch = track.IsPercussion ? 59 : 100;
        int rows = maxPitch - minPitch + 1;
        float rowHeight = grid.Height / (float)rows;
        long length = Math.Max(1, project.Song.LengthTicks);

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
                int width = Math.Max(3, (int)Math.Round(note.DurationTicks / (double)length * grid.Width));
                int row = maxPitch - note.Pitch;
                int y = grid.Y + (int)(row * rowHeight) + 1;
                int height = Math.Max(3, (int)Math.Ceiling(rowHeight) - 2);
                yield return new PianoRollNoteHit(clip, note, new Rectangle(x, y, width, height));
            }
        }
    }

    public static bool TryMapPoint(
        Rectangle bounds,
        ProjectDocument project,
        SongTrack track,
        Point point,
        out long absoluteTick,
        out int pitch)
    {
        Rectangle grid = GetNoteGrid(bounds, track);
        if (!grid.Contains(point))
        {
            absoluteTick = 0;
            pitch = 60;
            return false;
        }

        long length = Math.Max(1, project.Song.LengthTicks);
        double normalizedX = Math.Clamp((point.X - grid.X) / (double)Math.Max(1, grid.Width), 0.0, 1.0);
        long rawTick = (long)Math.Round(normalizedX * length);
        long snap = Math.Max(1, project.Song.TicksPerQuarterNote / 2L);
        absoluteTick = Math.Clamp((long)Math.Round(rawTick / (double)snap) * snap, 0, Math.Max(0, length - snap));

        int minPitch = track.IsPercussion ? 35 : 28;
        int maxPitch = track.IsPercussion ? 59 : 100;
        int rows = maxPitch - minPitch + 1;
        float rowHeight = grid.Height / (float)rows;
        int row = Math.Clamp((int)((point.Y - grid.Y) / Math.Max(0.001f, rowHeight)), 0, rows - 1);
        pitch = Math.Clamp(maxPitch - row, minPitch, maxPitch);
        return true;
    }

    public static SongClip? FindClipAtTick(SongTrack track, long absoluteTick)
    {
        return track.Clips.FirstOrDefault(clip => absoluteTick >= clip.StartTick && absoluteTick < clip.EndTick)
            ?? track.Clips.OrderBy(clip => Math.Abs(clip.StartTick - absoluteTick)).FirstOrDefault();
    }
}

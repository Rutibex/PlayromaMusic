using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using PlayromaMusic.Game.Rendering;

namespace PlayromaMusic.Game.Ui;

/// <summary>
/// Lightweight choice field used in place of platform popup controls. The menu is
/// rendered inside the MonoGame backbuffer, so it cannot extend outside the window,
/// lose mouse capture, or sit behind another Gum control.
/// </summary>
internal sealed class ChoiceField
{
    private readonly List<string> _items = new();

    public ChoiceField(string id, Action<int> selectionChanged)
    {
        Id = id;
        SelectionChanged = selectionChanged;
    }

    public string Id { get; }

    public Rectangle Bounds { get; set; }

    public bool Visible { get; set; }

    public bool IsEnabled { get; set; } = true;

    public int MaxVisibleRows { get; set; } = 12;

    public int SelectedIndex { get; private set; } = -1;

    public IReadOnlyList<string> Items => _items;

    public Action<int> SelectionChanged { get; }

    public string SelectedText => SelectedIndex >= 0 && SelectedIndex < _items.Count
        ? _items[SelectedIndex]
        : _items.Count == 0 ? "No choices" : "Choose...";

    public void SetItems(IEnumerable<string> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        string? previous = SelectedIndex >= 0 && SelectedIndex < _items.Count ? _items[SelectedIndex] : null;
        _items.Clear();
        _items.AddRange(items);
        if (previous is not null)
        {
            SelectedIndex = _items.FindIndex(item => string.Equals(item, previous, StringComparison.Ordinal));
        }
        if (SelectedIndex < 0 && _items.Count > 0)
        {
            SelectedIndex = 0;
        }
    }

    public void SetSelectedIndexSilently(int index)
    {
        SelectedIndex = _items.Count == 0 ? -1 : Math.Clamp(index, 0, _items.Count - 1);
    }

    internal void CommitSelection(int index)
    {
        if (!IsEnabled || index < 0 || index >= _items.Count)
        {
            return;
        }

        SelectedIndex = index;
        SelectionChanged(index);
    }
}

internal sealed class ChoiceMenuController
{
    private const int RowHeight = 27;
    private const int ScrollBarWidth = 20;
    private const int ScrollButtonHeight = 20;
    private readonly List<ChoiceField> _fields = new();
    private ChoiceField? _active;
    private int _scrollOffset;
    private int _highlightedIndex = -1;
    private bool _draggingScrollThumb;
    private int _scrollThumbGrabOffset;

    public bool IsOpen => _active is not null;

    public ChoiceField Create(string id, Action<int> selectionChanged, int maxVisibleRows = 12)
    {
        ChoiceField field = new(id, selectionChanged)
        {
            MaxVisibleRows = maxVisibleRows
        };
        _fields.Add(field);
        return field;
    }

    public void Close()
    {
        _active = null;
        _draggingScrollThumb = false;
        _highlightedIndex = -1;
    }

    public bool HandleInput(
        MouseState mouse,
        MouseState previousMouse,
        KeyboardState keyboard,
        KeyboardState previousKeyboard,
        int viewportWidth,
        int viewportHeight)
    {
        Point point = new(mouse.X, mouse.Y);
        bool leftPressed = mouse.LeftButton == ButtonState.Pressed && previousMouse.LeftButton == ButtonState.Released;
        bool leftReleased = mouse.LeftButton == ButtonState.Released && previousMouse.LeftButton == ButtonState.Pressed;
        bool rightPressed = mouse.RightButton == ButtonState.Pressed && previousMouse.RightButton == ButtonState.Released;
        int wheelDelta = mouse.ScrollWheelValue - previousMouse.ScrollWheelValue;

        if (_active is null)
        {
            if (!leftPressed)
            {
                return false;
            }

            ChoiceField? field = _fields.LastOrDefault(item => item.Visible && item.IsEnabled && item.Bounds.Contains(point));
            if (field is null)
            {
                return false;
            }

            Open(field, viewportWidth, viewportHeight);
            return true;
        }

        ChoiceField active = _active;
        if (!active.Visible || !active.IsEnabled || active.Items.Count == 0)
        {
            Close();
            return true;
        }

        MenuGeometry geometry = CalculateGeometry(active, viewportWidth, viewportHeight);

        if (rightPressed || Pressed(keyboard, previousKeyboard, Keys.Escape))
        {
            Close();
            return true;
        }

        if (wheelDelta != 0)
        {
            ScrollBy(wheelDelta > 0 ? -3 : 3, geometry.VisibleRows);
        }

        if (Pressed(keyboard, previousKeyboard, Keys.Up))
        {
            MoveHighlight(-1, geometry.VisibleRows);
        }
        else if (Pressed(keyboard, previousKeyboard, Keys.Down))
        {
            MoveHighlight(1, geometry.VisibleRows);
        }
        else if (Pressed(keyboard, previousKeyboard, Keys.PageUp))
        {
            MoveHighlight(-geometry.VisibleRows, geometry.VisibleRows);
        }
        else if (Pressed(keyboard, previousKeyboard, Keys.PageDown))
        {
            MoveHighlight(geometry.VisibleRows, geometry.VisibleRows);
        }
        else if (Pressed(keyboard, previousKeyboard, Keys.Home))
        {
            _highlightedIndex = 0;
            EnsureHighlightedVisible(geometry.VisibleRows);
        }
        else if (Pressed(keyboard, previousKeyboard, Keys.End))
        {
            _highlightedIndex = active.Items.Count - 1;
            EnsureHighlightedVisible(geometry.VisibleRows);
        }
        else if (Pressed(keyboard, previousKeyboard, Keys.Enter) && _highlightedIndex >= 0)
        {
            int chosen = _highlightedIndex;
            Close();
            active.CommitSelection(chosen);
            return true;
        }

        if (leftPressed && active.Bounds.Contains(point))
        {
            Close();
            return true;
        }

        if (geometry.HasScrollBar)
        {
            if (leftPressed && geometry.UpButton.Contains(point))
            {
                ScrollBy(-1, geometry.VisibleRows);
                return true;
            }
            if (leftPressed && geometry.DownButton.Contains(point))
            {
                ScrollBy(1, geometry.VisibleRows);
                return true;
            }
            if (leftPressed && geometry.Thumb.Contains(point))
            {
                _draggingScrollThumb = true;
                _scrollThumbGrabOffset = point.Y - geometry.Thumb.Y;
                return true;
            }
            if (leftPressed && geometry.Track.Contains(point))
            {
                if (point.Y < geometry.Thumb.Y)
                {
                    ScrollBy(-geometry.VisibleRows, geometry.VisibleRows);
                }
                else if (point.Y >= geometry.Thumb.Bottom)
                {
                    ScrollBy(geometry.VisibleRows, geometry.VisibleRows);
                }
                return true;
            }
        }

        if (_draggingScrollThumb)
        {
            if (mouse.LeftButton == ButtonState.Pressed)
            {
                SetScrollFromThumb(point.Y - _scrollThumbGrabOffset, geometry);
            }
            if (leftReleased)
            {
                _draggingScrollThumb = false;
            }
            return true;
        }

        if (geometry.ListArea.Contains(point))
        {
            int row = (point.Y - geometry.ListArea.Y) / RowHeight;
            int index = _scrollOffset + row;
            if (index >= 0 && index < active.Items.Count)
            {
                _highlightedIndex = index;
                if (leftPressed)
                {
                    Close();
                    active.CommitSelection(index);
                    return true;
                }
            }
        }
        else if (!geometry.Popup.Contains(point) && leftPressed)
        {
            Close();
        }

        return true;
    }

    public void Draw(SpriteBatch batch, Texture2D pixel, BitmapFont font, int viewportWidth, int viewportHeight, Point mousePosition)
    {
        foreach (ChoiceField field in _fields)
        {
            if (!field.Visible)
            {
                continue;
            }
            DrawField(batch, pixel, font, field, ReferenceEquals(field, _active));
        }

        if (_active is null || !_active.Visible || _active.Items.Count == 0)
        {
            return;
        }

        MenuGeometry geometry = CalculateGeometry(_active, viewportWidth, viewportHeight);
        DrawShadow(batch, pixel, geometry.Popup);
        Fill(batch, pixel, geometry.Popup, new Color(18, 22, 31));
        Border(batch, pixel, geometry.Popup, new Color(105, 196, 235));

        int maxCharacters = Math.Max(6, (geometry.ListArea.Width - 16) / 6);
        for (int row = 0; row < geometry.VisibleRows; row++)
        {
            int index = _scrollOffset + row;
            if (index >= _active.Items.Count)
            {
                break;
            }

            Rectangle rowBounds = new(geometry.ListArea.X, geometry.ListArea.Y + (row * RowHeight), geometry.ListArea.Width, RowHeight);
            bool hovered = rowBounds.Contains(mousePosition);
            bool highlighted = index == _highlightedIndex;
            bool selected = index == _active.SelectedIndex;
            if (hovered || highlighted)
            {
                Fill(batch, pixel, rowBounds, new Color(49, 76, 103));
            }
            else if (selected)
            {
                Fill(batch, pixel, rowBounds, new Color(39, 58, 77));
            }
            if (selected)
            {
                Fill(batch, pixel, new Rectangle(rowBounds.X, rowBounds.Y, 3, rowBounds.Height), new Color(82, 208, 230));
            }

            font.DrawString(
                batch,
                Truncate(_active.Items[index], maxCharacters),
                new Vector2(rowBounds.X + 8, rowBounds.Y + 9),
                selected ? new Color(238, 245, 252) : new Color(214, 224, 238),
                1,
                maxCharacters);
        }

        if (geometry.HasScrollBar)
        {
            Fill(batch, pixel, geometry.ScrollBar, new Color(12, 15, 21));
            Border(batch, pixel, geometry.ScrollBar, new Color(63, 75, 94));
            DrawScrollButton(batch, pixel, font, geometry.UpButton, "UP");
            DrawScrollButton(batch, pixel, font, geometry.DownButton, "DN");
            Fill(batch, pixel, geometry.Track, new Color(25, 31, 41));
            Fill(batch, pixel, geometry.Thumb, new Color(73, 132, 164));
            Border(batch, pixel, geometry.Thumb, new Color(114, 206, 237));
        }

    }

    private void Open(ChoiceField field, int viewportWidth, int viewportHeight)
    {
        _active = field;
        _highlightedIndex = field.SelectedIndex >= 0 ? field.SelectedIndex : 0;
        MenuGeometry geometry = CalculateGeometry(field, viewportWidth, viewportHeight);
        _scrollOffset = Math.Clamp(
            _highlightedIndex - (geometry.VisibleRows / 2),
            0,
            Math.Max(0, field.Items.Count - geometry.VisibleRows));
        _draggingScrollThumb = false;
    }

    private void ScrollBy(int amount, int visibleRows)
    {
        if (_active is null)
        {
            return;
        }
        _scrollOffset = Math.Clamp(_scrollOffset + amount, 0, Math.Max(0, _active.Items.Count - visibleRows));
    }

    private void MoveHighlight(int amount, int visibleRows)
    {
        if (_active is null || _active.Items.Count == 0)
        {
            return;
        }
        _highlightedIndex = Math.Clamp(_highlightedIndex + amount, 0, _active.Items.Count - 1);
        EnsureHighlightedVisible(visibleRows);
    }

    private void EnsureHighlightedVisible(int visibleRows)
    {
        if (_active is null)
        {
            return;
        }
        if (_highlightedIndex < _scrollOffset)
        {
            _scrollOffset = _highlightedIndex;
        }
        else if (_highlightedIndex >= _scrollOffset + visibleRows)
        {
            _scrollOffset = _highlightedIndex - visibleRows + 1;
        }
        _scrollOffset = Math.Clamp(_scrollOffset, 0, Math.Max(0, _active.Items.Count - visibleRows));
    }

    private void SetScrollFromThumb(int proposedTop, MenuGeometry geometry)
    {
        if (_active is null || !geometry.HasScrollBar)
        {
            return;
        }
        int availableTravel = Math.Max(1, geometry.Track.Height - geometry.Thumb.Height);
        int clampedTop = Math.Clamp(proposedTop, geometry.Track.Y, geometry.Track.Bottom - geometry.Thumb.Height);
        double normalized = (clampedTop - geometry.Track.Y) / (double)availableTravel;
        int maximumOffset = Math.Max(0, _active.Items.Count - geometry.VisibleRows);
        _scrollOffset = (int)Math.Round(normalized * maximumOffset);
    }

    private MenuGeometry CalculateGeometry(ChoiceField field, int viewportWidth, int viewportHeight)
    {
        int preferredRows = Math.Clamp(field.MaxVisibleRows, 4, 18);
        int rows = Math.Min(preferredRows, Math.Max(1, field.Items.Count));
        int popupWidth = Math.Clamp(Math.Max(field.Bounds.Width, 250), 180, Math.Max(180, viewportWidth - 24));
        int popupHeight = rows * RowHeight;
        int spaceBelow = viewportHeight - field.Bounds.Bottom - 12;
        int spaceAbove = field.Bounds.Top - 12;

        bool openDown = spaceBelow >= Math.Min(popupHeight, RowHeight * 4) || spaceBelow >= spaceAbove;
        int available = Math.Max(RowHeight * 3, openDown ? spaceBelow : spaceAbove);
        rows = Math.Clamp(Math.Min(rows, available / RowHeight), 1, Math.Max(1, field.Items.Count));
        popupHeight = rows * RowHeight;

        int x = Math.Clamp(field.Bounds.X, 12, Math.Max(12, viewportWidth - popupWidth - 12));
        int y = openDown ? field.Bounds.Bottom + 2 : field.Bounds.Top - popupHeight - 2;
        y = Math.Clamp(y, 12, Math.Max(12, viewportHeight - popupHeight - 12));
        Rectangle popup = new(x, y, popupWidth, popupHeight);
        bool hasScrollBar = field.Items.Count > rows;
        Rectangle listArea = new(popup.X, popup.Y, popup.Width - (hasScrollBar ? ScrollBarWidth : 0), popup.Height);
        Rectangle scrollBar = hasScrollBar
            ? new Rectangle(popup.Right - ScrollBarWidth, popup.Y, ScrollBarWidth, popup.Height)
            : Rectangle.Empty;
        Rectangle upButton = hasScrollBar
            ? new Rectangle(scrollBar.X, scrollBar.Y, scrollBar.Width, ScrollButtonHeight)
            : Rectangle.Empty;
        Rectangle downButton = hasScrollBar
            ? new Rectangle(scrollBar.X, scrollBar.Bottom - ScrollButtonHeight, scrollBar.Width, ScrollButtonHeight)
            : Rectangle.Empty;
        Rectangle track = hasScrollBar
            ? new Rectangle(scrollBar.X + 2, upButton.Bottom, scrollBar.Width - 4, Math.Max(1, downButton.Y - upButton.Bottom))
            : Rectangle.Empty;

        Rectangle thumb = Rectangle.Empty;
        if (hasScrollBar)
        {
            int maximumOffset = Math.Max(1, field.Items.Count - rows);
            int thumbHeight = Math.Clamp((int)Math.Round(track.Height * (rows / (double)field.Items.Count)), 18, track.Height);
            int travel = Math.Max(0, track.Height - thumbHeight);
            int thumbY = track.Y + (int)Math.Round((_scrollOffset / (double)maximumOffset) * travel);
            thumb = new Rectangle(track.X, thumbY, track.Width, thumbHeight);
        }

        return new MenuGeometry(popup, listArea, scrollBar, upButton, downButton, track, thumb, rows, hasScrollBar);
    }

    private static void DrawField(SpriteBatch batch, Texture2D pixel, BitmapFont font, ChoiceField field, bool open)
    {
        Color background = field.IsEnabled
            ? open ? new Color(54, 75, 96) : new Color(56, 57, 58)
            : new Color(38, 40, 44);
        Color border = open ? new Color(105, 205, 242) : new Color(78, 91, 110);
        Fill(batch, pixel, field.Bounds, background);
        Border(batch, pixel, field.Bounds, border);
        int maxCharacters = Math.Max(4, (field.Bounds.Width - 34) / 6);
        font.DrawString(
            batch,
            Truncate(field.SelectedText, maxCharacters),
            new Vector2(field.Bounds.X + 8, field.Bounds.Y + Math.Max(6, (field.Bounds.Height - 7) / 2)),
            field.IsEnabled ? new Color(239, 244, 250) : new Color(119, 126, 138),
            1,
            maxCharacters);
        int cx = field.Bounds.Right - 17;
        int cy = field.Bounds.Y + (field.Bounds.Height / 2) - 1;
        Fill(batch, pixel, new Rectangle(cx - 4, cy - 2, 9, 2), new Color(42, 185, 207));
        Fill(batch, pixel, new Rectangle(cx - 2, cy, 5, 2), new Color(42, 185, 207));
        Fill(batch, pixel, new Rectangle(cx, cy + 2, 1, 2), new Color(42, 185, 207));
    }

    private static void DrawScrollButton(SpriteBatch batch, Texture2D pixel, BitmapFont font, Rectangle bounds, string text)
    {
        Fill(batch, pixel, bounds, new Color(35, 44, 58));
        Border(batch, pixel, bounds, new Color(69, 84, 106));
        font.DrawString(batch, text, new Vector2(bounds.X + 3, bounds.Y + 7), new Color(210, 225, 239), 1, 3);
    }

    private static void DrawShadow(SpriteBatch batch, Texture2D pixel, Rectangle bounds)
    {
        Fill(batch, pixel, new Rectangle(bounds.X + 5, bounds.Y + 5, bounds.Width, bounds.Height), new Color(0, 0, 0, 135));
    }

    private static void Fill(SpriteBatch batch, Texture2D pixel, Rectangle rectangle, Color color)
    {
        if (rectangle.Width > 0 && rectangle.Height > 0)
        {
            batch.Draw(pixel, rectangle, color);
        }
    }

    private static void Border(SpriteBatch batch, Texture2D pixel, Rectangle rectangle, Color color)
    {
        if (rectangle.Width <= 0 || rectangle.Height <= 0)
        {
            return;
        }
        batch.Draw(pixel, new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, 1), color);
        batch.Draw(pixel, new Rectangle(rectangle.X, rectangle.Bottom - 1, rectangle.Width, 1), color);
        batch.Draw(pixel, new Rectangle(rectangle.X, rectangle.Y, 1, rectangle.Height), color);
        batch.Draw(pixel, new Rectangle(rectangle.Right - 1, rectangle.Y, 1, rectangle.Height), color);
    }

    private static string Truncate(string text, int maximum) =>
        text.Length <= maximum ? text : text[..Math.Max(0, maximum - 3)] + "...";

    private static bool Pressed(KeyboardState current, KeyboardState previous, Keys key) =>
        current.IsKeyDown(key) && previous.IsKeyUp(key);

    private readonly record struct MenuGeometry(
        Rectangle Popup,
        Rectangle ListArea,
        Rectangle ScrollBar,
        Rectangle UpButton,
        Rectangle DownButton,
        Rectangle Track,
        Rectangle Thumb,
        int VisibleRows,
        bool HasScrollBar);
}

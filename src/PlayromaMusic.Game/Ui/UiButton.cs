using Microsoft.Xna.Framework;

namespace PlayromaMusic.Game.Ui;

internal sealed class UiButton
{
    public required string Label { get; set; }
    public required Rectangle Bounds { get; set; }
    public required Action Click { get; init; }
    public Func<bool>? Enabled { get; init; }

    public bool IsEnabled => Enabled?.Invoke() ?? true;
}

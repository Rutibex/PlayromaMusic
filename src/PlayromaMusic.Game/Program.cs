namespace PlayromaMusic.Game;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using PlayromaMusicGame game = new();
        game.Run();
    }
}

namespace PlayromaMusic.Game;

internal static class AppPaths
{
    private static string Documents { get; } = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    public static string Root { get; } = Path.Combine(Documents, "PlayromaMusic");
    public static string DefaultProject => Path.Combine(Root, "current.playroma.json");
    public static string Exports => Path.Combine(Root, "Exports");
    public static string SoundFonts => Path.Combine(Root, "SoundFonts");
    public static string Native => Path.Combine(Root, "Native");
    public static string StylePacks => Path.Combine(Root, "StylePacks");
    public static string Plugins => Path.Combine(Root, "Plugins");
    public static string ReferenceMidi => Path.Combine(Root, "ReferenceMidi");
    public static string Blueprints => Path.Combine(Root, "Blueprints");
    public static string Corpora => Path.Combine(Root, "Corpora");

    public static void EnsureCreated()
    {
        Directory.CreateDirectory(Root);
        foreach (string directory in ManagedDirectories()) Directory.CreateDirectory(directory);
        MigrateLegacyData();
    }

    private static IEnumerable<string> ManagedDirectories()
    {
        yield return Exports;
        yield return SoundFonts;
        yield return Native;
        yield return StylePacks;
        yield return Plugins;
        yield return ReferenceMidi;
        yield return Blueprints;
        yield return Corpora;
    }

    private static void MigrateLegacyData()
    {
        string legacyProduct = "Procedural" + "MidiStudio";
        string[] legacyRoots =
        [
            Path.Combine(Documents, legacyProduct, "Stage8"),
            Path.Combine(Documents, "PlayromaMusic", "Stage8")
        ];

        foreach (string legacyRoot in legacyRoots)
        {
            if (!Directory.Exists(legacyRoot) || PathsEqual(legacyRoot, Root)) continue;
            foreach (string directoryName in new[] { "Exports", "SoundFonts", "Native", "StylePacks", "Plugins", "ReferenceMidi", "Blueprints", "Corpora" })
            {
                CopyDirectoryIfMissing(Path.Combine(legacyRoot, directoryName), Path.Combine(Root, directoryName));
            }

            string legacyProject = Path.Combine(legacyRoot, "current-stage8.pms.json");
            if (File.Exists(legacyProject) && !File.Exists(DefaultProject)) File.Copy(legacyProject, DefaultProject);
        }
    }

    private static void CopyDirectoryIfMissing(string source, string destination)
    {
        if (!Directory.Exists(source)) return;
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            string relative = Path.GetRelativePath(source, file);
            string target = Path.Combine(destination, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            if (!File.Exists(target)) File.Copy(file, target);
        }
    }

    private static bool PathsEqual(string left, string right) => string.Equals(
        Path.GetFullPath(left).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
        Path.GetFullPath(right).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}

using System;
using System.Collections.Generic;
using System.IO;

namespace ParasiteShooter.Settings;

/// <summary>
/// The folder of the saves. <see cref="Find"/> tries several places because the usual one may
/// be missing (a fresh Linux home has no <c>~/.config</c>) or read-only.
/// </summary>
/// <param name="FullPath">An existing folder that accepts new files.</param>
/// <param name="IsTemporary">True if the system may erase the folder, so the player must be warned.</param>
public sealed record SaveFolder(string FullPath, bool IsTemporary)
{
    /// <summary>Name of the folder created inside the chosen place.</summary>
    public const string FolderName = "ParasiteShooter";

    /// <summary>
    /// Finds the folder. Windows: %APPDATA%\ParasiteShooter. Linux/macOS: the system's
    /// application data folder (<c>~/.config</c> on Linux). Then the home folder, then the
    /// temporary folder.
    /// </summary>
    public static SaveFolder Find() => Choose(
        new Func<string>[]
        {
            // Create: without it, a missing folder is returned as an empty text, and an empty
            // text plus a file name would silently mean "wherever the game was started from".
            () => Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create),
            () => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        },
        Path.GetTempPath());

    /// <summary>Full path of a save.</summary>
    /// <param name="fileName">File name, e.g. "settings.json".</param>
    public string PathOf(string fileName) => Path.Combine(FullPath, fileName);

    /// <summary>The first place that works, or the temporary one. Apart from <see cref="Find"/> so it can be tested.</summary>
    /// <param name="places">Functions that return a place; they may fail or return an empty text.</param>
    /// <param name="temporary">Last resort.</param>
    internal static SaveFolder Choose(IEnumerable<Func<string>> places, string temporary)
    {
        foreach (var place in places)
        {
            try
            {
                var root = place();
                if (Path.IsPathRooted(root))
                {
                    var folder = Path.Combine(root, FolderName);
                    CheckWritable(folder);
                    return new SaveFolder(folder, IsTemporary: false);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Missing or read-only: the next place may work.
            }
        }

        return new SaveFolder(Path.Combine(temporary, FolderName), IsTemporary: true);
    }

    /// <summary>Creates the folder and writes a tiny file: the only reliable test on every system.</summary>
    private static void CheckWritable(string folder)
    {
        Directory.CreateDirectory(folder);
        var probe = Path.Combine(folder, ".write-test");
        File.WriteAllText(probe, string.Empty);
        File.Delete(probe);
    }
}

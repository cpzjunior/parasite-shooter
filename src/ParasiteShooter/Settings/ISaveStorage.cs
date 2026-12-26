using System.IO;

namespace ParasiteShooter.Settings;

/// <summary>Keeps small named texts: files on desktop and phone, the browser's storage on the web.</summary>
public interface ISaveStorage
{
    /// <summary>True if the system may erase the saves, so the player must be warned.</summary>
    bool IsTemporary { get; }

    /// <summary>Reads a save, or returns null if it does not exist.</summary>
    /// <param name="name">Name of the save, e.g. "settings.json".</param>
    string? Read(string name);

    /// <summary>Creates or replaces a save.</summary>
    /// <param name="name">Name of the save.</param>
    /// <param name="text">Content.</param>
    void Write(string name, string text);
}

/// <summary>Saves as files in a folder.</summary>
public sealed class FileSaves : ISaveStorage
{
    private readonly SaveFolder _folder;

    /// <summary>Uses a folder, which is created on the first write.</summary>
    /// <param name="folder">Where the files go.</param>
    public FileSaves(SaveFolder folder)
    {
        _folder = folder;
    }

    /// <inheritdoc />
    public bool IsTemporary => _folder.IsTemporary;

    /// <inheritdoc />
    public string? Read(string name)
    {
        var path = _folder.PathOf(name);
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }

    /// <inheritdoc />
    public void Write(string name, string text)
    {
        Directory.CreateDirectory(_folder.FullPath);
        File.WriteAllText(_folder.PathOf(name), text);
    }
}

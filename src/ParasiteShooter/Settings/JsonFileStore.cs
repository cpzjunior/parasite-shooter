using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParasiteShooter.Settings;

/// <summary>
/// Loads and saves one object as a JSON file in the user's app-data folder. Used for both the
/// settings and the campaign. A missing or broken file never stops the game: it just
/// falls back to a fresh object.
/// </summary>
/// <typeparam name="T">Type to persist; needs a parameterless constructor.</typeparam>
public sealed class JsonFileStore<T>
    where T : class, new()
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _path;
    private readonly Action<T>? _sanitize;

    /// <summary>Creates a store for a file.</summary>
    /// <param name="path">Full path of the JSON file.</param>
    /// <param name="sanitize">Optional fix-up applied after loading (clamping values, etc.).</param>
    public JsonFileStore(string path, Action<T>? sanitize = null)
    {
        _path = path;
        _sanitize = sanitize;
    }

    /// <summary>
    /// Path of a file in the game's data folder.
    /// Windows: %APPDATA%\ParasiteShooter. Linux/macOS: ~/.config/ParasiteShooter.
    /// </summary>
    /// <param name="fileName">File name, e.g. "settings.json".</param>
    public static string PathInAppData(string fileName) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ParasiteShooter",
        fileName);

    /// <summary>Reads the file, or returns a new object if it is missing or invalid.</summary>
    public T Load()
    {
        T value;
        try
        {
            value = File.Exists(_path)
                ? JsonSerializer.Deserialize<T>(File.ReadAllText(_path), JsonOptions) ?? new T()
                : new T();
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            value = new T();
        }

        _sanitize?.Invoke(value);
        return value;
    }

    /// <summary>Writes the object; failures are ignored because losing preferences is not fatal.</summary>
    /// <param name="value">Object to save.</param>
    public void Save(T value)
    {
        try
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(_path, JsonSerializer.Serialize(value, JsonOptions));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The session keeps working with the values in memory.
        }
    }
}

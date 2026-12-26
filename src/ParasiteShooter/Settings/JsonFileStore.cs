using System;
using System.IO;
using System.Text.Json;

namespace ParasiteShooter.Settings;

/// <summary>
/// Loads and saves one object as JSON (see <see cref="ISaveStorage"/>). Used for the
/// settings and the campaign. A missing or broken save never stops the game: it just
/// falls back to a fresh object.
/// </summary>
/// <typeparam name="T">Type to persist; needs a parameterless constructor and a line in <c>GameJson</c>.</typeparam>
public sealed class JsonFileStore<T>
    where T : class, new()
{
    private readonly ISaveStorage _storage;
    private readonly string _name;
    private readonly Action<T>? _sanitize;

    /// <summary>Creates a store for one save.</summary>
    /// <param name="storage">Where the saves are kept.</param>
    /// <param name="name">Name of the save, e.g. "settings.json".</param>
    /// <param name="sanitize">Optional fix-up applied after loading (clamping values, etc.).</param>
    public JsonFileStore(ISaveStorage storage, string name, Action<T>? sanitize = null)
    {
        _storage = storage;
        _name = name;
        _sanitize = sanitize;
    }

    /// <summary>Reads the save, or returns a new object if it is missing or invalid.</summary>
    public T Load()
    {
        T value;
        try
        {
            value = _storage.Read(_name) is { } json
                ? (T?)JsonSerializer.Deserialize(json, typeof(T), GameJson.Default) ?? new T()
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
            _storage.Write(_name, JsonSerializer.Serialize(value, typeof(T), GameJson.Default));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The session keeps working with the values in memory.
        }
    }
}

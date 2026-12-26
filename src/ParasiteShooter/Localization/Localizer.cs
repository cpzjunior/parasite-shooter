using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using ParasiteShooter.Settings;

namespace ParasiteShooter.Localization;

/// <summary>
/// Resolves text keys ("menu.survival") to the current language. Screens ask for keys
/// every frame, so changing the language takes effect immediately.
/// </summary>
public sealed class Localizer
{
    private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _tables;

    /// <summary>Creates a localizer from already loaded tables.</summary>
    /// <param name="tables">One key → text table per language code.</param>
    /// <param name="languageCode">Initial language.</param>
    public Localizer(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> tables, string languageCode)
    {
        _tables = tables;
        Current = LanguageCatalog.Find(languageCode);
    }

    /// <summary>Language currently in use.</summary>
    public Language Current { get; private set; }

    /// <summary>Culture of the current language, used to format numbers.</summary>
    public CultureInfo Culture => CultureInfo.GetCultureInfo(Current.Code);

    /// <summary>Switches the language; the next frame is already drawn in it.</summary>
    /// <param name="languageCode">Culture code.</param>
    public void SetLanguage(string languageCode) => Current = LanguageCatalog.Find(languageCode);

    /// <summary>Text of a key in the current language (falls back to English, then to "[key]").</summary>
    /// <param name="key">Translation key.</param>
    public string Get(string key) => GetIn(Current.Code, key);

    /// <summary>Text of a key in a specific language, regardless of the current one.</summary>
    /// <param name="languageCode">Culture code.</param>
    /// <param name="key">Translation key.</param>
    public string GetIn(string languageCode, string key)
    {
        if (TryGet(languageCode, key, out var text) || TryGet(LanguageCatalog.Fallback.Code, key, out text))
        {
            return text;
        }

        // Visible in game, so missing translations are easy to spot.
        return $"[{key}]";
    }

    /// <summary>Text of a key with <c>{0}</c>, <c>{1}</c>... placeholders filled in.</summary>
    /// <param name="key">Translation key.</param>
    /// <param name="arguments">Values for the placeholders.</param>
    public string Format(string key, params object[] arguments) =>
        string.Format(Culture, Get(key), arguments);

    /// <summary>Loads one JSON table per language using the supplied stream opener.</summary>
    /// <param name="openLanguageFile">Opens the file of a language code (the game uses MonoGame's TitleContainer).</param>
    /// <param name="languageCode">Initial language.</param>
    public static Localizer Load(Func<string, Stream> openLanguageFile, string languageCode)
    {
        var tables = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var language in LanguageCatalog.All)
        {
            using var stream = openLanguageFile(language.Code);
            tables[language.Code] = ParseTable(stream);
        }

        return new Localizer(tables, languageCode);
    }

    /// <summary>Reads a flat JSON object of key → text.</summary>
    /// <param name="stream">JSON content.</param>
    public static IReadOnlyDictionary<string, string> ParseTable(Stream stream) =>
        JsonSerializer.Deserialize(stream, GameJson.Default.DictionaryStringString)
        ?? new Dictionary<string, string>();

    /// <summary>Looks a key up in one language table.</summary>
    private bool TryGet(string languageCode, string key, out string text)
    {
        text = string.Empty;
        return _tables.TryGetValue(languageCode, out var table)
            && table.TryGetValue(key, out text!);
    }
}

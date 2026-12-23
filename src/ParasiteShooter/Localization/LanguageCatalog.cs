using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ParasiteShooter.Localization;

/// <summary>A language the game is translated into.</summary>
/// <param name="Code">Culture code; also the file name in Content/Lang ("pt-BR" → pt-BR.json).</param>
/// <param name="NativeName">Name written in the language itself, as shown in menus.</param>
public sealed record Language(string Code, string NativeName);

/// <summary>
/// Supported languages. To add one: create Content/Lang/{code}.json with the same keys
/// as en.json and register it here. The tests check that no key is missing.
/// </summary>
public static class LanguageCatalog
{
    /// <summary>English (also the fallback for missing keys).</summary>
    public static Language English { get; } = new("en", "English");

    /// <summary>Brazilian Portuguese.</summary>
    public static Language PortugueseBrazil { get; } = new("pt-BR", "Português (Brasil)");

    /// <summary>Spanish.</summary>
    public static Language Spanish { get; } = new("es", "Español");

    /// <summary>Italian.</summary>
    public static Language Italian { get; } = new("it", "Italiano");

    /// <summary>German.</summary>
    public static Language German { get; } = new("de", "Deutsch");

    /// <summary>All languages, in menu order.</summary>
    public static IReadOnlyList<Language> All { get; } = new[] { English, PortugueseBrazil, Spanish, Italian, German };

    /// <summary>Language used when a key or a language is missing.</summary>
    public static Language Fallback => English;

    /// <summary>Codes of every language.</summary>
    public static IReadOnlyCollection<string> Codes { get; } = All.Select(language => language.Code).ToArray();

    /// <summary>Finds a language by code (case-insensitive), or returns <see cref="Fallback"/>.</summary>
    /// <param name="code">Culture code.</param>
    public static Language Find(string? code) =>
        All.FirstOrDefault(language => string.Equals(language.Code, code, StringComparison.OrdinalIgnoreCase)) ?? Fallback;

    /// <summary>Best guess from the operating system, used to preselect the first-run screen.</summary>
    /// <param name="culture">Usually <see cref="CultureInfo.CurrentUICulture"/>.</param>
    public static Language FromCulture(CultureInfo culture) => culture.TwoLetterISOLanguageName switch
    {
        "pt" => PortugueseBrazil,
        "es" => Spanish,
        "it" => Italian,
        "de" => German,
        _ => English,
    };
}

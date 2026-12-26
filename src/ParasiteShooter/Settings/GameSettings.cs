using System;
using System.Collections.Generic;
using System.Linq;

namespace ParasiteShooter.Settings;

/// <summary>Devices that drive the parasite.</summary>
public enum ControlScheme
{
    /// <summary>WASD moves, the mouse aims (default).</summary>
    KeyboardMouse,

    /// <summary>Only the keyboard: aiming and shooting are automatic.</summary>
    Keyboard,

    /// <summary>Left stick moves, right stick aims and shoots.</summary>
    Gamepad,

    /// <summary>One thumb steers, the other aims; without the second one, aiming is automatic.</summary>
    Touch,
}

/// <summary>Color scheme of the whole game. The actual colors live in <c>Rendering/Themes.cs</c>.</summary>
public enum ThemeId
{
    /// <summary>Dark blue (default).</summary>
    Midnight,

    /// <summary>Green phosphor, like an old monitor.</summary>
    RetroGreen,

    /// <summary>Purple and orange.</summary>
    Sunset,

    /// <summary>Light theme.</summary>
    Paper,
}

/// <summary>Color of the parasite.</summary>
public enum ParasiteColor
{
    /// <summary>Cyan.</summary>
    Cyan,

    /// <summary>Lime green (default).</summary>
    Lime,

    /// <summary>Gold.</summary>
    Gold,

    /// <summary>Violet.</summary>
    Violet,

    /// <summary>Orange.</summary>
    Orange,

    /// <summary>Pink.</summary>
    Pink,
}

/// <summary>
/// Player preferences persisted between sessions. Plain settable properties, because the
/// object is saved and loaded as JSON.
/// </summary>
public sealed class GameSettings
{
    /// <summary>Highest value of every volume.</summary>
    public const int MaxVolume = 100;

    /// <summary>Null until the player picks a language on first launch.</summary>
    public string? Language { get; set; }

    /// <summary>Overall volume (0-100), applied on top of music and effects.</summary>
    public int MasterVolume { get; set; } = 80;

    /// <summary>Menu music volume (0-100).</summary>
    public int MusicVolume { get; set; } = 60;

    /// <summary>Sound effects volume (0-100).</summary>
    public int SfxVolume { get; set; } = 80;

    /// <summary>Devices that drive the parasite.</summary>
    public ControlScheme Control { get; set; } = ControlScheme.KeyboardMouse;

    /// <summary>Borderless fullscreen instead of a window.</summary>
    public bool Fullscreen { get; set; }

    /// <summary>Color scheme.</summary>
    public ThemeId Theme { get; set; } = ThemeId.Midnight;

    /// <summary>Color of the parasite.</summary>
    public ParasiteColor ParasiteColor { get; set; } = ParasiteColor.Lime;

    /// <summary>Screen shake. Some players find motion effects uncomfortable.</summary>
    public bool VisualEffects { get; set; } = true;

    /// <summary>Fixes values that may have been hand-edited or saved by an older version.</summary>
    /// <param name="supportedLanguages">Language codes the game knows.</param>
    public void Sanitize(IEnumerable<string> supportedLanguages)
    {
        MasterVolume = Math.Clamp(MasterVolume, 0, MaxVolume);
        MusicVolume = Math.Clamp(MusicVolume, 0, MaxVolume);
        SfxVolume = Math.Clamp(SfxVolume, 0, MaxVolume);
        Control = Enum.IsDefined(Control) ? Control : ControlScheme.KeyboardMouse;
        Theme = Enum.IsDefined(Theme) ? Theme : ThemeId.Midnight;
        ParasiteColor = Enum.IsDefined(ParasiteColor) ? ParasiteColor : ParasiteColor.Lime;

        if (Language is not null && !supportedLanguages.Contains(Language))
        {
            Language = null;
        }
    }
}

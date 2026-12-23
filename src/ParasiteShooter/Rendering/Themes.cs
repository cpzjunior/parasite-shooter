using System;
using Microsoft.Xna.Framework;
using ParasiteShooter.Core.Organs;
using ParasiteShooter.Settings;

namespace ParasiteShooter.Rendering;

/// <summary>
/// Colors of the menus and texts. Scenes ask the <see cref="Renderer"/> for its current theme
/// instead of hard-coding colors, so switching themes is instant.
/// </summary>
/// <param name="Background">Screen background.</param>
/// <param name="Panel">Boxes drawn over everything else.</param>
/// <param name="Line">Quiet decorations.</param>
/// <param name="Text">Main text.</param>
/// <param name="TextDim">Secondary text (hints, locked organs).</param>
/// <param name="Accent">Highlights: selected menu row, titles, biomass.</param>
/// <param name="Danger">Health lost, defeats and the guardian's bar.</param>
public sealed record Theme(
    Color Background,
    Color Panel,
    Color Line,
    Color Text,
    Color TextDim,
    Color Accent,
    Color Danger);

/// <summary>The available themes, indexed by <see cref="ThemeId"/>.</summary>
public static class ThemeCatalog
{
    /// <summary>Returns the colors of a theme.</summary>
    /// <param name="id">Which theme.</param>
    public static Theme Get(ThemeId id) => id switch
    {
        ThemeId.RetroGreen => new Theme(
            new Color(6, 18, 10), new Color(14, 34, 20), new Color(40, 90, 52), new Color(170, 255, 170),
            new Color(90, 150, 100), new Color(220, 255, 120), new Color(255, 150, 90)),
        ThemeId.Sunset => new Theme(
            new Color(38, 16, 46), new Color(56, 26, 66), new Color(110, 64, 120), new Color(255, 232, 220),
            new Color(190, 150, 170), new Color(255, 176, 84), new Color(255, 92, 122)),
        ThemeId.Paper => new Theme(
            new Color(238, 233, 220), new Color(250, 247, 238), new Color(196, 186, 166), new Color(40, 40, 48),
            new Color(118, 110, 100), new Color(190, 76, 26), new Color(196, 44, 72)),
        _ => new Theme(
            new Color(11, 15, 26), new Color(20, 27, 45), new Color(48, 62, 92), new Color(230, 236, 245),
            new Color(128, 142, 170), new Color(255, 206, 84), new Color(255, 107, 129)),
    };
}

/// <summary>Colors of the inside of an organ.</summary>
/// <param name="Floor">Fluid.</param>
/// <param name="Wall">Tissue.</param>
/// <param name="WallEdge">Border of the tissue.</param>
/// <param name="Decoration">Particles carried by the current.</param>
public sealed record OrganPalette(Color Floor, Color Wall, Color WallEdge, Color Decoration)
{
    /// <summary>Mixes the natural color of an organ with the theme, so both always match.</summary>
    /// <param name="organ">Which organ.</param>
    /// <param name="theme">Current theme.</param>
    public static OrganPalette Create(OrganId organ, Theme theme)
    {
        var tint = organ switch
        {
            OrganId.Bloodstream => new Color(200, 30, 45),
            OrganId.Heart => new Color(215, 45, 90),
            OrganId.Lungs => new Color(235, 140, 150),
            OrganId.Intestines => new Color(215, 140, 70),
            OrganId.Liver => new Color(160, 80, 45),
            OrganId.Brain => new Color(165, 115, 215),
            _ => throw new ArgumentOutOfRangeException(nameof(organ), organ, "Unknown organ."),
        };

        var wall = Color.Lerp(theme.Background, tint, 0.55f);
        return new OrganPalette(
            Color.Lerp(theme.Background, tint, 0.16f),
            wall,
            Color.Lerp(wall, theme.Text, 0.3f),
            Color.Lerp(theme.Background, tint, 0.3f));
    }
}

/// <summary>Colors of the parasite, indexed by <see cref="ParasiteColor"/>.</summary>
public static class ParasiteColors
{
    /// <summary>Returns the color of an option.</summary>
    /// <param name="color">Which option.</param>
    public static Color Get(ParasiteColor color) => color switch
    {
        ParasiteColor.Cyan => new Color(72, 200, 240),
        ParasiteColor.Lime => new Color(140, 225, 70),
        ParasiteColor.Gold => new Color(240, 190, 60),
        ParasiteColor.Violet => new Color(160, 120, 255),
        ParasiteColor.Orange => new Color(255, 140, 50),
        ParasiteColor.Pink => new Color(255, 110, 200),
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, "Unknown parasite color."),
    };
}

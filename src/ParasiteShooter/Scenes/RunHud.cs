using System;
using Microsoft.Xna.Framework;
using ParasiteShooter.Core;
using ParasiteShooter.Core.Directors;
using ParasiteShooter.Localization;
using ParasiteShooter.Rendering;

namespace ParasiteShooter.Scenes;

/// <summary>Health, biomass, objective, guardian and announcements, drawn over the organ.</summary>
public sealed class RunHud
{
    private const int BarWidth = 260;
    private readonly IWorldView _world;
    private readonly WaveDirector? _waves;
    private readonly RunEffects _effects;
    private readonly Localizer _text;

    /// <summary>Creates the HUD of a run.</summary>
    /// <param name="world">The run.</param>
    /// <param name="waves">Survival director, or null in the campaign.</param>
    /// <param name="effects">Announcements.</param>
    /// <param name="text">Translations.</param>
    public RunHud(IWorldView world, WaveDirector? waves, RunEffects effects, Localizer text)
    {
        _world = world;
        _waves = waves;
        _effects = effects;
        _text = text;
    }

    /// <summary>Draws the HUD.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="parasiteColor">Color chosen by the player.</param>
    public void Draw(Renderer renderer, Color parasiteColor)
    {
        var theme = renderer.Theme;
        var parasite = _world.Parasite;

        renderer.FillRect(16, 16, BarWidth + 16, 116, theme.Panel * 0.85f);
        var share = parasite.Health / parasite.Stats.MaxHealth;
        DrawBar(renderer, new Rectangle(24, 24, BarWidth, 26), share, share < 0.3f ? theme.Danger : parasiteColor);
        renderer.DrawText(
            renderer.UiFont,
            $"{MathF.Ceiling(parasite.Health):0}/{parasite.Stats.MaxHealth:0}",
            new Vector2(24 + BarWidth / 2f, 24f),
            Color.White,
            TextAlign.Center,
            0.62f);

        // Venom: a thin bar below the health, red while shooting is blocked.
        DrawBar(renderer, new Rectangle(24, 54, BarWidth, 12), parasite.Venom, parasite.IsDry ? theme.Danger : new Color(190, 130, 255));

        renderer.FillCircle(new Vector2(36f, 88f), 8f, new Color(255, 206, 84));
        renderer.DrawText(renderer.UiFont, _text.Format("run.biomass", _world.Biomass), new Vector2(52f, 75f), theme.Text, TextAlign.Left, 0.65f);
        renderer.DrawFitted(renderer.UiFont, Objective(), new Vector2(26f, 103f), BarWidth, theme.Accent, TextAlign.Left, 0.6f);

        DrawGuardian(renderer);
        DrawAnnouncement(renderer);
    }

    /// <summary>What to do now.</summary>
    private string Objective()
    {
        if (_waves is not null)
        {
            return _text.Format("run.wave", Math.Max(1, _waves.Wave));
        }

        var infected = 0;
        foreach (var target in _world.Targets)
        {
            infected += target.IsInfected ? 1 : 0;
        }

        return infected < _world.Targets.Count
            ? _text.Format("run.objective.infect", infected, _world.Targets.Count)
            : _text.Get("run.objective.guardian");
    }

    /// <summary>Name and health of the guardian at the bottom of the screen.</summary>
    private void DrawGuardian(Renderer renderer)
    {
        if (_world.Guardian is not { Guardian: { } spec } guardian)
        {
            return;
        }

        renderer.FillRect(332, 640, 616, 62, renderer.Theme.Panel * 0.85f);
        renderer.DrawText(renderer.UiFont, _text.Get($"guardian.{spec.Id}"), new Vector2(640f, 643f), renderer.Theme.Text, TextAlign.Center, 0.7f);
        DrawBar(renderer, new Rectangle(340, 676, 600, 16), guardian.Health / guardian.MaxHealth, renderer.Theme.Danger);
    }

    /// <summary>Announcement in the upper part, away from the parasite.</summary>
    private void DrawAnnouncement(Renderer renderer)
    {
        var opacity = _effects.AnnouncementOpacity;
        if (opacity <= 0f)
        {
            return;
        }

        var hasDetail = _effects.AnnouncementDetail.Length > 0;
        renderer.FillRect(0, 150, renderer.Width, hasDetail ? 100 : 70, renderer.Theme.Panel * (0.7f * opacity));
        renderer.DrawFitted(renderer.TitleFont, _effects.Announcement, new Vector2(640f, 158f), 1200f, renderer.Theme.Text * opacity, scale: 0.62f);
        if (hasDetail)
        {
            renderer.DrawText(renderer.UiFont, _effects.AnnouncementDetail, new Vector2(640f, 210f), renderer.Theme.Accent * opacity, TextAlign.Center, 0.8f);
        }
    }

    /// <summary>A horizontal bar.</summary>
    private static void DrawBar(Renderer renderer, Rectangle area, float share, Color color)
    {
        renderer.FillRect(area, new Color(24, 12, 24));
        renderer.FillRect(area.X + 2, area.Y + 2, (area.Width - 4) * Math.Clamp(share, 0f, 1f), area.Height - 4, Color.Lerp(color, Color.Black, 0.25f));
    }
}

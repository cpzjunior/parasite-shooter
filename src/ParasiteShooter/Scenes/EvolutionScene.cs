using System;
using Microsoft.Xna.Framework;
using ParasiteShooter.Audio;
using ParasiteShooter.Core.Evolution;
using ParasiteShooter.Rendering;
using ParasiteShooter.UI;

namespace ParasiteShooter.Scenes;

/// <summary>Where biomass becomes upgrades.</summary>
public sealed class EvolutionScene : Scene
{
    private static readonly UpgradeKind[] Kinds = Enum.GetValues<UpgradeKind>();
    private readonly IScene _returnTo;
    private readonly Menu _menu;

    /// <summary>Builds one row per upgrade.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="returnTo">Scene to go back to.</param>
    public EvolutionScene(GameServices services, IScene returnTo)
        : base(services)
    {
        _returnTo = returnTo;
        _menu = new Menu { Top = 210f, Width = 800f, RowHeight = 50f, TextScale = 0.9f, OnBack = GoBack };
        foreach (var kind in Kinds)
        {
            _menu.Add(new ButtonItem(
                () => Text.Get($"upgrade.{kind}"),
                () => Buy(kind),
                () => ValueOf(kind),
                () => Genome.NextCost(kind) <= Services.Campaign.Biomass));
        }

        _menu.Add(new ButtonItem(() => Text.Get("options.back"), GoBack));
    }

    private Genome Genome => Services.Campaign.Genome;

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("campaign.evolve"), 50f);
        renderer.DrawText(renderer.UiFont, Text.Format("run.biomass", Services.Campaign.Biomass), new Vector2(640f, 135f), renderer.Theme.Accent, TextAlign.Center);
        _menu.Draw(renderer);

        if (_menu.SelectedIndex < Kinds.Length)
        {
            ScreenDrawing.DrawFooter(renderer, Text.Get($"upgrade.{Kinds[_menu.SelectedIndex]}.help"), 595f);
        }

        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>Level and price of the next one.</summary>
    private string ValueOf(UpgradeKind kind)
    {
        var level = Text.Format("evolution.level", Genome.LevelOf(kind), Core.Evolution.Genome.MaxLevel);
        return Genome.NextCost(kind) is { } cost
            ? $"{level}  ·  {Text.Format("evolution.cost", cost)}"
            : $"{level}  ·  {Text.Get("evolution.max")}";
    }

    /// <summary>Buys and saves at once, so closing the game never loses a purchase.</summary>
    private void Buy(UpgradeKind kind)
    {
        if (Services.Campaign.TryBuy(kind))
        {
            Services.Audio.Play(SoundCue.Evolved);
            Services.SaveCampaign();
        }
    }

    /// <summary>Returns to the scene that opened this one.</summary>
    private void GoBack() => Services.Scenes.Switch(_returnTo);
}

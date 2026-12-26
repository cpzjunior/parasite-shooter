using System.Linq;
using Microsoft.Xna.Framework;
using ParasiteShooter.Core.Organs;
using ParasiteShooter.Rendering;
using ParasiteShooter.UI;

namespace ParasiteShooter.Scenes;

/// <summary>Campaign hub: the organs, the evolution screen and the reset.</summary>
public sealed class CampaignScene : Scene
{
    private const float MenuTop = 130f;
    private readonly Menu _menu;
    private readonly Menu _resetMenu;
    private bool _askingReset;

    /// <summary>Builds the menus.</summary>
    /// <param name="services">Shared game services.</param>
    public CampaignScene(GameServices services)
        : base(services)
    {
        _menu = new Menu { Top = MenuTop, Width = 760f, RowHeight = 48f, TextScale = 0.9f, OnBack = GoBack };
        foreach (var rules in OrganCatalog.All)
        {
            var organ = rules.Id;
            _menu.Add(new ButtonItem(
                () => $"{(int)organ + 1}. {Text.Get($"organ.{organ}")}",
                () => Services.Scenes.Switch(new BriefingScene(Services, organ)),
                () => StatusOf(organ),
                () => Services.Campaign.IsUnlocked(organ)));
        }

        _menu
            .Add(new ButtonItem(
                () => Text.Get("campaign.evolve"),
                () => Services.Scenes.Switch(new EvolutionScene(Services, this)),
                () => Text.Format("run.biomass", Services.Campaign.Biomass)))
            .Add(new ButtonItem(() => Text.Get("campaign.reset"), () => _askingReset = true, enabled: () => Services.Campaign.HasStarted))
            .Add(new ButtonItem(() => Text.Get("options.back"), GoBack));

        // Preselects the next organ to conquer: Enter, Enter and the game continues.
        _menu.Select(OrganCatalog.All.Count(rules => Services.Campaign.Conquered.Contains(rules.Id)));

        _resetMenu = new Menu { Top = 400f, Width = 480f, OnBack = () => _askingReset = false }
            .Add(new ButtonItem(() => Text.Get("campaign.resetNo"), () => _askingReset = false))
            .Add(new ButtonItem(() => Text.Get("campaign.resetYes"), Reset));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        (_askingReset ? _resetMenu : _menu).Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("menu.campaign"), 40f);

        if (_askingReset)
        {
            renderer.DrawWrapped(renderer.UiFont, Text.Get("campaign.resetConfirm"), 640f, 260f, 900f, renderer.Theme.Danger, 0.9f);
            _resetMenu.Draw(renderer);
            return;
        }

        _menu.Draw(renderer);
        renderer.DrawWrapped(renderer.UiFont, Help(), 640f, 580f, 1050f, renderer.Theme.TextDim, 0.75f);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>Explains the highlighted row.</summary>
    private string Help()
    {
        var index = _menu.SelectedIndex;
        if (index >= OrganCatalog.All.Count)
        {
            return index == OrganCatalog.All.Count ? Text.Get("campaign.evolve.help") : string.Empty;
        }

        var organ = (OrganId)index;
        return Text.Get(Services.Campaign.IsUnlocked(organ) ? $"organ.{organ}.rule" : "campaign.locked.help");
    }

    /// <summary>Conquered, open or locked.</summary>
    private string StatusOf(OrganId organ) => Text.Get(
        Services.Campaign.Conquered.Contains(organ) ? "campaign.conquered"
        : Services.Campaign.IsUnlocked(organ) ? "campaign.open"
        : "campaign.locked");

    /// <summary>Erases the campaign and starts another one, with new maps.</summary>
    private void Reset()
    {
        Services.Campaign.Reset();
        Services.SaveCampaign();
        _askingReset = false;
        _menu.Select(0);
    }

    /// <summary>Returns to the main menu.</summary>
    private void GoBack() => Services.Scenes.Switch(new MainMenuScene(Services));
}

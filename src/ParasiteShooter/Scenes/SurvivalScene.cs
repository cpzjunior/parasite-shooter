using System.Linq;
using Microsoft.Xna.Framework;
using ParasiteShooter.Core.Organs;
using ParasiteShooter.Rendering;
using ParasiteShooter.UI;

namespace ParasiteShooter.Scenes;

/// <summary>Survival setup: choose an organ among those already reached in the campaign.</summary>
public sealed class SurvivalScene : Scene
{
    private readonly Menu _menu;
    private OrganId _organ;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="returnTo">Scene to go back to.</param>
    public SurvivalScene(GameServices services, IScene returnTo)
        : base(services)
    {
        var organs = OrganCatalog.All.Select(rules => rules.Id).Where(services.Campaign.IsUnlocked).ToArray();
        _menu = new Menu { Top = 330f, Width = 760f, OnBack = () => Services.Scenes.Switch(returnTo) }
            .Add(new ButtonItem(
                () => Text.Get("survival.start"),
                () => Services.Scenes.Switch(new PlayScene(Services, new RunSetup(RunMode.Survival, _organ)))))
            .Add(new ChoiceItem<OrganId>(
                () => Text.Get("survival.organ"),
                organs,
                () => _organ,
                organ => _organ = organ,
                organ => Text.Get($"organ.{organ}")))
            .Add(new ButtonItem(() => Text.Get("options.back"), () => Services.Scenes.Switch(returnTo)));
    }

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
        ScreenDrawing.DrawTitle(renderer, Text.Get("menu.survival"));
        renderer.DrawWrapped(renderer.UiFont, Text.Get("survival.help"), 640f, 150f, 960f, renderer.Theme.Text, 0.8f);
        renderer.DrawText(renderer.UiFont, Text.Format("survival.best", Services.Campaign.BestWave), new Vector2(640f, 262f), renderer.Theme.Accent, TextAlign.Center, 0.9f);
        _menu.Draw(renderer);
        renderer.DrawWrapped(renderer.UiFont, Text.Get($"organ.{_organ}.rule"), 640f, 550f, 1000f, renderer.Theme.TextDim, 0.75f);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }
}

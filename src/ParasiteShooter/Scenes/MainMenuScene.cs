using Microsoft.Xna.Framework;
using ParasiteShooter.Rendering;
using ParasiteShooter.UI;

namespace ParasiteShooter.Scenes;

/// <summary>Title screen: campaign, survival, options and quit.</summary>
public sealed class MainMenuScene : Scene
{
    private readonly Menu _menu;
    private readonly Menu _quitMenu;
    private bool _askingToQuit;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    public MainMenuScene(GameServices services)
        : base(services)
    {
        // The "back" of a phone asks to quit too; elsewhere it does nothing here.
        _menu = new Menu { Top = 320f, OnBack = services.Platform.AsksBeforeQuitting ? Quit : null }
            .Add(new ButtonItem(() => Text.Get("menu.campaign"), () => Services.Scenes.Switch(new CampaignScene(Services))))
            .Add(new ButtonItem(() => Text.Get("menu.survival"), () => Services.Scenes.Switch(new SurvivalScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))));

        if (services.Platform.CanQuit)
        {
            _menu.Add(new ButtonItem(() => Text.Get("menu.quit"), Quit));
        }

        // "Cancel" comes first, so it is the one selected.
        _quitMenu = new Menu { Top = 350f, Width = 520f, OnBack = CancelQuit }
            .Add(new ButtonItem(() => Text.Get("quit.no"), CancelQuit))
            .Add(new ButtonItem(() => Text.Get("quit.yes"), Services.Quit));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        (_askingToQuit ? _quitMenu : _menu).Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);

        renderer.DrawText(renderer.TitleFont, GameInfo.Title, new Vector2(640f, 140f), renderer.Theme.Text, TextAlign.Center);
        renderer.DrawText(renderer.UiFont, Text.Get("menu.subtitle"), new Vector2(640f, 230f), renderer.Theme.Accent, TextAlign.Center);

        _menu.Draw(renderer);

        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
        renderer.DrawText(renderer.UiFont, GameInfo.Version, new Vector2(1260f, 695f), renderer.Theme.TextDim * 0.6f, TextAlign.Right, 0.55f);

        if (_askingToQuit)
        {
            ScreenDrawing.Dim(renderer);
            renderer.FillRect(300f, 260f, 680f, 230f, renderer.Theme.Panel);
            renderer.DrawText(renderer.UiFont, Text.Get("quit.confirm"), new Vector2(640f, 285f), renderer.Theme.Accent, TextAlign.Center);
            _quitMenu.Draw(renderer);
        }
    }

    /// <summary>Closes the game, after a question on systems that need it.</summary>
    private void Quit()
    {
        if (!Services.Platform.AsksBeforeQuitting)
        {
            Services.Quit();
            return;
        }

        _quitMenu.Select(0);
        _askingToQuit = true;
    }

    /// <summary>Closes the question and goes back to the menu.</summary>
    private void CancelQuit() => _askingToQuit = false;
}

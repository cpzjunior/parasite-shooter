using Microsoft.Xna.Framework;
using ParasiteShooter.Rendering;

namespace ParasiteShooter.Scenes;

/// <summary>The end of the story, shown once, when the brain is conquered for the first time.</summary>
public sealed class EndingScene : Scene
{
    /// <summary>Creates the scene.</summary>
    /// <param name="services">Shared game services.</param>
    public EndingScene(GameServices services)
        : base(services)
    {
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        if (Input.Confirm || Input.Back || Input.LeftClicked)
        {
            Services.Scenes.Switch(new CampaignScene(Services));
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        renderer.DrawFitted(renderer.TitleFont, Text.Get("ending.title"), new Vector2(640f, 130f), 1200f, Services.PlayerColor, scale: 0.9f);
        renderer.DrawWrapped(renderer.UiFont, Text.Get("ending.text"), 640f, 270f, 960f, renderer.Theme.Text, 0.9f);
        renderer.DrawWrapped(renderer.UiFont, Text.Get("ending.next"), 640f, 520f, 960f, renderer.Theme.Accent, 0.8f);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("briefing.continue"));
    }
}

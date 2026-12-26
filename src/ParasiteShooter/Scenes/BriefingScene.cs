using Microsoft.Xna.Framework;
using ParasiteShooter.Audio;
using ParasiteShooter.Core.Organs;
using ParasiteShooter.Rendering;

namespace ParasiteShooter.Scenes;

/// <summary>Before an organ: the story, the rule that changes and the real biology behind it.</summary>
public sealed class BriefingScene : Scene
{
    private readonly OrganId _organ;

    /// <summary>Creates the briefing of an organ.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="organ">Which organ.</param>
    public BriefingScene(GameServices services, OrganId organ)
        : base(services)
    {
        _organ = organ;
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        if (Input.Back)
        {
            Services.Audio.Play(SoundCue.MenuBack);
            Services.Scenes.Switch(new CampaignScene(Services));
        }
        else if (Input.Confirm || Input.LeftClicked)
        {
            Services.Audio.Play(SoundCue.MenuConfirm);
            Services.Scenes.Switch(new PlayScene(Services, new RunSetup(RunMode.Campaign, _organ)));
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        var theme = renderer.Theme;
        var font = renderer.UiFont;

        renderer.DrawText(font, Text.Format("briefing.number", (int)_organ + 1, OrganCatalog.All.Count), new Vector2(640f, 56f), theme.TextDim, TextAlign.Center, 0.8f);
        renderer.DrawText(renderer.TitleFont, Text.Get($"organ.{_organ}"), new Vector2(640f, 92f), theme.Text, TextAlign.Center);

        var y = 190f;
        y += renderer.DrawWrapped(font, Text.Get($"organ.{_organ}.story"), 640f, y, 1000f, theme.Text, 0.85f) + 24f;
        y += renderer.DrawWrapped(font, Text.Get($"organ.{_organ}.rule"), 640f, y, 1000f, theme.Accent, 0.85f) + 24f;

        renderer.DrawText(font, Text.Get("briefing.science"), new Vector2(640f, y), theme.Text, TextAlign.Center, 0.75f);
        y += 32f;
        renderer.DrawWrapped(font, Text.Get($"organ.{_organ}.science"), 640f, y, 1000f, theme.TextDim, 0.75f);

        ScreenDrawing.DrawFooter(renderer, Services.Hint("briefing.continue"));
    }
}

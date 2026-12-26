using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ParasiteShooter.Core.Events;
using ParasiteShooter.Core.Organs;
using ParasiteShooter.Rendering;
using ParasiteShooter.UI;

namespace ParasiteShooter.Scenes;

/// <summary>Shows how a run ended and what was earned. The progress was already saved when it opens.</summary>
public sealed class ResultScene : Scene
{
    private readonly Func<string> _title;
    private readonly bool _isGood;
    private readonly IReadOnlyList<Func<string>> _lines;
    private readonly Menu _menu;

    private ResultScene(
        GameServices services,
        Func<string> title,
        bool isGood,
        IReadOnlyList<Func<string>> lines,
        IReadOnlyList<(string LabelKey, Func<IScene> Next)> actions)
        : base(services)
    {
        _title = title;
        _isGood = isGood;
        _lines = lines;
        _menu = new Menu { Top = 450f };
        foreach (var (labelKey, next) in actions)
        {
            _menu.Add(new ButtonItem(() => Text.Get(labelKey), () => Services.Scenes.Switch(next())));
        }
    }

    /// <summary>Records a campaign attempt and builds its result.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">What was played.</param>
    /// <param name="ending">How it ended.</param>
    public static ResultScene ForCampaign(GameServices services, RunSetup setup, RunEnded ending)
    {
        var campaign = services.Campaign;
        var wasComplete = campaign.IsComplete;
        var earned = campaign.RecordAttempt(setup.Organ, ending.Won, ending.Biomass);
        services.SaveCampaign();

        var text = services.Localizer;
        var lines = new List<Func<string>>
        {
            () => text.Format("result.destroyed", ending.Destroyed),
            () => text.Format("result.time", TimeSpan.FromSeconds(ending.Seconds).ToString(@"m\:ss")),
            () => text.Format(ending.Won ? "result.biomass" : "result.biomassHalf", earned, campaign.Biomass),
        };

        var actions = new List<(string, Func<IScene>)>();
        if (campaign.IsComplete && !wasComplete)
        {
            actions.Add(("result.continue", () => new EndingScene(services)));
        }
        else
        {
            if (!ending.Won)
            {
                actions.Add(("result.retry", () => new PlayScene(services, setup)));
            }

            actions.Add(("campaign.evolve", () => new EvolutionScene(services, new CampaignScene(services))));
            actions.Add(("menu.campaign", () => new CampaignScene(services)));
        }

        return new ResultScene(
            services,
            () => ending.Won
                ? text.Format("result.conquered", text.Get($"organ.{setup.Organ}"))
                : text.Get("result.eliminated"),
            ending.Won,
            lines,
            actions);
    }

    /// <summary>Records a survival run and builds its result.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">What was played.</param>
    /// <param name="ending">How it ended.</param>
    /// <param name="wavesCleared">Waves completely cleared.</param>
    public static ResultScene ForSurvival(GameServices services, RunSetup setup, RunEnded ending, int wavesCleared)
    {
        var isRecord = services.Campaign.RecordSurvival(wavesCleared);
        services.SaveCampaign();

        var text = services.Localizer;
        return new ResultScene(
            services,
            () => text.Format("result.waves", wavesCleared),
            isRecord,
            new Func<string>[]
            {
                () => text.Format("result.destroyed", ending.Destroyed),
                () => text.Format("result.time", TimeSpan.FromSeconds(ending.Seconds).ToString(@"m\:ss")),
                () => isRecord ? text.Get("result.newRecord") : text.Format("survival.best", services.Campaign.BestWave),
            },
            new (string, Func<IScene>)[]
            {
                ("result.retry", () => new PlayScene(services, setup)),
                ("result.menu", () => new MainMenuScene(services)),
            });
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
        var theme = renderer.Theme;
        renderer.DrawFitted(renderer.TitleFont, _title(), new Vector2(640f, 120f), 1180f, _isGood ? Services.PlayerColor : theme.Danger);

        var y = 240f;
        foreach (var line in _lines)
        {
            renderer.DrawText(renderer.UiFont, line(), new Vector2(640f, y), theme.Text, TextAlign.Center, 0.85f);
            y += 48f;
        }

        _menu.Draw(renderer);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }
}

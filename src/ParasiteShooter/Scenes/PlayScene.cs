using System;
using System.Linq;
using Microsoft.Xna.Framework;
using ParasiteShooter.Audio;
using ParasiteShooter.Core;
using ParasiteShooter.Core.Controllers;
using ParasiteShooter.Core.Directors;
using ParasiteShooter.Core.Events;
using ParasiteShooter.Input;
using ParasiteShooter.Rendering;
using ParasiteShooter.Settings;
using ParasiteShooter.UI;

namespace ParasiteShooter.Scenes;

/// <summary>
/// The game itself, for campaign and survival. It connects the pieces and controls the flow
/// (pause, choice of upgrades, end); rules live in <see cref="World"/> and drawing in
/// <see cref="OrganDrawing"/>, <see cref="RunHud"/> and <see cref="RunEffects"/>.
/// </summary>
public sealed class PlayScene : Scene
{
    /// <summary>Time to see the final explosion before the result.</summary>
    private const float EndSeconds = 1.8f;

    private const float HintSeconds = 9f;

    private readonly RunSetup _setup;
    private readonly EventBus _events = new();
    private readonly World _world;
    private readonly WaveDirector? _waves;
    private readonly Camera _camera;
    private readonly OrganDrawing _drawing;
    private readonly Menu _pauseMenu;
    private RunEffects? _effects;
    private RunHud? _hud;
    private IParasiteController? _controller;
    private Menu? _upgradeMenu;
    private RunEnded? _ending;
    private float _endTimer = EndSeconds;
    private float _hintTimer;
    private bool _paused;

    /// <summary>Prepares a run.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">What to play.</param>
    public PlayScene(GameServices services, RunSetup setup)
        : base(services)
    {
        _setup = setup;
        (_world, _waves) = setup.Build(services.Campaign, _events, GameServices.NewSeed());
        _camera = new Camera(services.Renderer.Width, services.Renderer.Height, _world.Map.Size, _world.Parasite.Position);
        _drawing = new OrganDrawing(_world, _camera);

        // The scene lives as long as this bus, so this subscription never needs to be disposed.
        _events.Subscribe<RunEnded>(ended => _ending = ended);

        // Only the first organ explains the objective: afterwards everybody knows it.
        _hintTimer = setup.Mode == RunMode.Survival || setup.Organ == 0 ? HintSeconds : 0f;

        _pauseMenu = new Menu { Top = 320f, Width = 480f, OnBack = () => SetPaused(false) }
            .Add(new ButtonItem(() => Text.Get("pause.resume"), () => SetPaused(false)))
            .Add(new ButtonItem(() => Text.Get("pause.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("pause.quit"), Leave));
    }

    /// <inheritdoc />
    public override bool PlaysMenuMusic => false;

    /// <summary>Also runs when returning from the options, where the control scheme may have changed.</summary>
    public override void Enter()
    {
        _effects = new RunEffects(Services, _events, _world, _camera);
        _hud = new RunHud(_world, _waves, _effects, Text);
        _controller = ParasiteControllerFactory.Create(Services.Settings.Control, Input, _camera);
        UpdateMouseCursor();
    }

    /// <inheritdoc />
    public override void Exit()
    {
        _effects?.Dispose();
        Services.SetMouseVisible(true);
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        if (_paused)
        {
            _pauseMenu.Update(Input, Services.Audio);
            return;
        }

        if (_ending is { } ending)
        {
            UpdateEnding(ending, deltaSeconds);
            return;
        }

        if (_waves is { IsWaiting: true })
        {
            UpdateUpgradeChoice(deltaSeconds);
            return;
        }

        if (Input.Pause || PauseButtonTapped())
        {
            Pause();
            return;
        }

        if (GameInfo.IsDebugBuild && Input.DebugForceWin && _setup.Mode == RunMode.Campaign)
        {
            _world.Finish(won: true);
        }
        else if (GameInfo.IsDebugBuild && Input.DebugForceLoss)
        {
            _world.Finish(won: false);
        }

        _world.Update(deltaSeconds, _controller!.GetCommand(_world, deltaSeconds));
        _hintTimer = MathF.Max(0f, _hintTimer - deltaSeconds);
        UpdatePicture(deltaSeconds);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        _drawing.Draw(renderer, Services.PlayerColor, _effects!.Particles);
        _drawing.DrawMap(renderer, renderer.Width - 16, 16, Services.PlayerColor);
        _hud!.Draw(renderer, Services.PlayerColor);

        if (_hintTimer > 0f)
        {
            DrawHint(renderer);
        }

        if (!_paused && _upgradeMenu is null && _ending is null)
        {
            DrawTouchControls(renderer);
        }

        if (_paused)
        {
            ScreenDrawing.Dim(renderer);
            renderer.DrawText(renderer.TitleFont, Text.Get("pause.title"), new Vector2(640f, 200f), Color.White, TextAlign.Center);
            DrawMenuPanel(renderer, 300, 200);
            _pauseMenu.Draw(renderer);
        }
        else if (_upgradeMenu is not null)
        {
            DrawUpgradeChoice(renderer);
        }
        else if (UsesCrosshair)
        {
            DrawCrosshair(renderer);
        }
    }

    /// <summary>True while the mouse aims.</summary>
    private bool UsesCrosshair => Services.Settings.Control == ControlScheme.KeyboardMouse;

    /// <summary>Everything that keeps moving even after the run ends.</summary>
    private void UpdatePicture(float deltaSeconds)
    {
        _effects!.Update(deltaSeconds);
        _drawing.Update(deltaSeconds);
        _camera.Update(_world.Parasite.Position, deltaSeconds);
    }

    /// <summary>Waits a moment and goes to the result.</summary>
    private void UpdateEnding(RunEnded ending, float deltaSeconds)
    {
        UpdatePicture(deltaSeconds);
        _endTimer -= deltaSeconds;
        if (_endTimer <= 0f)
        {
            Services.Scenes.Switch(_setup.Mode == RunMode.Campaign
                ? ResultScene.ForCampaign(Services, _setup, ending)
                : ResultScene.ForSurvival(Services, _setup, ending, _waves!.WavesCleared));
        }
    }

    /// <summary>Between waves: opens the menu once, then lets the player choose.</summary>
    private void UpdateUpgradeChoice(float deltaSeconds)
    {
        UpdatePicture(deltaSeconds);
        if (_upgradeMenu is null)
        {
            _upgradeMenu = new Menu { Top = 310f, Width = 640f };
            foreach (var kind in _waves!.Offers)
            {
                _upgradeMenu.Add(new ButtonItem(
                    () => Text.Get($"upgrade.{kind}"),
                    () =>
                    {
                        Services.Audio.Play(SoundCue.Evolved);
                        _waves.Choose(kind);
                        _upgradeMenu = null;
                        UpdateMouseCursor();
                    },
                    () => Text.Format("evolution.level", _world.Genome.LevelOf(kind) + 1, Core.Evolution.Genome.MaxLevel)));
            }

            UpdateMouseCursor();
            return;
        }

        _upgradeMenu.Update(Input, Services.Audio);
    }

    /// <summary>Opens the pause menu, unless there is nothing to pause: an ending or a choice of upgrades.</summary>
    public void Pause()
    {
        if (_paused || _ending is not null || _waves is { IsWaiting: true })
        {
            return;
        }

        _pauseMenu.Select(0);
        SetPaused(true);
    }

    /// <summary>True on the frame a finger taps the pause button.</summary>
    private bool PauseButtonTapped() => Input.Touches.Any(touch => touch.Started && TouchLayout.IsOnPause(touch.Position));

    /// <summary>The pause button and, when thumbs drive the parasite, the two sticks.</summary>
    private void DrawTouchControls(Renderer renderer)
    {
        if (_controller is TouchController fingers)
        {
            DrawStick(renderer, fingers.Move, TouchLayout.MoveHome, Services.PlayerColor);
            DrawStick(renderer, fingers.Aim, TouchLayout.AimHome, new Color(190, 130, 255));
        }
        else if (!Input.UsingTouch)
        {
            return;
        }

        var theme = renderer.Theme;
        renderer.FillCircle(TouchLayout.Pause, TouchLayout.PauseRadius, theme.Panel * 0.85f);
        renderer.FillRect(TouchLayout.Pause.X - 10f, TouchLayout.Pause.Y - 11f, 7f, 22f, theme.Text);
        renderer.FillRect(TouchLayout.Pause.X + 3f, TouchLayout.Pause.Y - 11f, 7f, 22f, theme.Text);
    }

    /// <summary>A stick, faint: a reminder over the organ. It gets stronger while it is held.</summary>
    private static void DrawStick(Renderer renderer, TouchStick stick, Vector2 home, Color color)
    {
        var center = stick.IsHeld ? stick.Center : home;
        var opacity = stick.IsHeld ? 0.5f : 0.28f;
        renderer.FillCircle(center, TouchStick.Radius, Color.Black * (opacity * 0.4f));
        renderer.DrawArc(center, TouchStick.Radius, 1f, 4f, Color.White * opacity);
        renderer.FillCircle(stick.IsHeld ? stick.Finger : center, 26f, color * opacity);
    }

    /// <summary>Opens or closes the pause menu.</summary>
    private void SetPaused(bool paused)
    {
        _paused = paused;
        UpdateMouseCursor();
    }

    /// <summary>The crosshair replaces the cursor while playing; menus need the real one.</summary>
    private void UpdateMouseCursor() =>
        Services.SetMouseVisible(_paused || _upgradeMenu is not null || !UsesCrosshair);

    /// <summary>Quits without recording the attempt.</summary>
    private void Leave() => Services.Scenes.Switch(_setup.Mode == RunMode.Campaign
        ? new CampaignScene(Services)
        : new MainMenuScene(Services));

    /// <summary>Objective and controls, at the bottom, during the first seconds.</summary>
    private void DrawHint(Renderer renderer)
    {
        var opacity = MathF.Min(1f, _hintTimer);
        renderer.FillRect(140, 590, 1000, 104, renderer.Theme.Panel * (0.85f * opacity));
        var objective = Text.Get(_setup.Mode == RunMode.Campaign ? "hint.campaign" : "hint.survival");
        var controls = Text.Get(Services.Settings.Control switch
        {
            ControlScheme.Keyboard => "control.help.keyboard",
            ControlScheme.Gamepad => "control.help.gamepad",
            ControlScheme.Touch => "control.help.touch",
            _ => "control.help.keyboardMouse",
        });
        renderer.DrawFitted(renderer.UiFont, objective, new Vector2(640f, 602f), 970f, renderer.Theme.Accent * opacity, scale: 0.7f);
        renderer.DrawFitted(renderer.UiFont, controls, new Vector2(640f, 646f), 970f, renderer.Theme.Text * opacity, scale: 0.7f);
    }

    /// <summary>Title, options and the description of the highlighted upgrade.</summary>
    private void DrawUpgradeChoice(Renderer renderer)
    {
        ScreenDrawing.Dim(renderer);
        renderer.DrawText(renderer.TitleFont, Text.Format("run.waveCleared", _waves!.WavesCleared), new Vector2(640f, 170f), Color.White, TextAlign.Center, 0.8f);
        renderer.DrawText(renderer.UiFont, Text.Get("run.chooseUpgrade"), new Vector2(640f, 245f), new Color(255, 206, 84), TextAlign.Center, 0.85f);
        DrawMenuPanel(renderer, 290, 260);
        _upgradeMenu!.Draw(renderer);

        var kind = _waves.Offers[_upgradeMenu.SelectedIndex];
        renderer.DrawFitted(renderer.UiFont, Text.Get($"upgrade.{kind}.help"), new Vector2(640f, 505f), 670f, renderer.Theme.Text, scale: 0.7f);
    }

    /// <summary>A panel behind the overlay menus: theme colors must be readable over any organ.</summary>
    private static void DrawMenuPanel(Renderer renderer, int top, int height) =>
        renderer.FillRect(290, top, 700, height, renderer.Theme.Panel);

    /// <summary>Aim marker at the mouse position.</summary>
    private void DrawCrosshair(Renderer renderer)
    {
        var center = Input.MousePosition;
        for (var pass = 0; pass < 2; pass++)
        {
            var color = pass == 0 ? new Color(24, 12, 24) : Color.White;
            var thickness = pass == 0 ? 6f : 2f;
            renderer.DrawArc(center, 13f, 1f, thickness, color);
            renderer.FillCircle(center, pass == 0 ? 4f : 2f, color);
        }
    }
}

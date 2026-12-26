using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ParasiteShooter.Audio;
using ParasiteShooter.Core.Evolution;
using ParasiteShooter.Input;
using ParasiteShooter.Localization;
using ParasiteShooter.Platform;
using ParasiteShooter.Rendering;
using ParasiteShooter.Scenes;
using ParasiteShooter.Settings;

namespace ParasiteShooter;

/// <summary>
/// MonoGame entry point and composition root: creates every service once, wires them
/// together and hands control to the <see cref="SceneManager"/>.
/// </summary>
/// <remarks>
/// MonoGame calls, in order: the constructor, <see cref="LoadContent"/>, then
/// <see cref="Update"/> and <see cref="Draw"/> about 60 times per second until the game exits.
/// </remarks>
public sealed class ParasiteGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly InputState _input = new();
    private readonly IGamePlatform _platform;
    private readonly IFrameCapture? _capture;
    private GameServices _services = null!;
    private SceneManager _scenes = null!;
    private Renderer _renderer = null!;
    private AudioService _audio = null!;
    private MusicService _music = null!;
    private Point _windowedSize = new(GameInfo.VirtualWidth, GameInfo.VirtualHeight);
    private bool _applyingGraphicsChanges;
    private bool _screenshotRequested;
    private string _toastText = string.Empty;
    private float _toastSeconds;

    /// <summary>Logic and drawing rate; also the frame rate of recorded videos.</summary>
    private const int FramesPerSecond = 60;

    /// <summary>MonoGame's default pause between frames while the window is in the background.</summary>
    private static readonly TimeSpan DefaultInactiveSleepTime = TimeSpan.FromMilliseconds(20);

    /// <summary>How long a capture message stays on screen, in seconds.</summary>
    private const float ToastSeconds = 2.5f;

    /// <summary>How long the warning about temporary saves stays on screen, in seconds.</summary>
    private const float WarningSeconds = 10f;

    /// <summary>Last part of <see cref="ToastSeconds"/> during which the message fades out.</summary>
    private const float ToastFadeSeconds = 0.5f;

    /// <summary>Configures the window and the game loop. No graphics resources exist yet.</summary>
    /// <param name="platform">What this system can do.</param>
    public ParasiteGame(IGamePlatform platform)
    {
        _platform = platform;
        _capture = platform.CreateCapture(GameInfo.VirtualWidth, GameInfo.VirtualHeight, FramesPerSecond);
        _graphics = new GraphicsDeviceManager(this) { SynchronizeWithVerticalRetrace = true };
        platform.SetUpScreen(_graphics);

        Content.RootDirectory = "Content";
        IsMouseVisible = true;

        // Fixed 60 Hz logic step: keeps the simulation deterministic.
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1d / FramesPerSecond);

        Window.Title = "Parasite Shooter";
        if (platform.HasWindow)
        {
            Window.AllowUserResizing = true;
            Window.ClientSizeChanged += OnClientSizeChanged;
        }
    }

    /// <summary>Switches between a window and borderless fullscreen.</summary>
    /// <param name="fullscreen">True for fullscreen.</param>
    public void SetFullscreen(bool fullscreen)
    {
        if (!_platform.HasWindow || _graphics.IsFullScreen == fullscreen)
        {
            return;
        }

        _applyingGraphicsChanges = true;

        if (fullscreen)
        {
            _windowedSize = new Point(_graphics.PreferredBackBufferWidth, _graphics.PreferredBackBufferHeight);
            var displayMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            _graphics.PreferredBackBufferWidth = displayMode.Width;
            _graphics.PreferredBackBufferHeight = displayMode.Height;
        }
        else
        {
            _graphics.PreferredBackBufferWidth = _windowedSize.X;
            _graphics.PreferredBackBufferHeight = _windowedSize.Y;
        }

        // Borderless fullscreen: no video mode switch, quick alt-tab.
        _graphics.HardwareModeSwitch = false;
        _graphics.IsFullScreen = fullscreen;
        _graphics.ApplyChanges();

        _applyingGraphicsChanges = false;
    }

    /// <summary>Loads settings, translations, sounds and fonts, then shows the first scene.</summary>
    protected override void LoadContent()
    {
        var saves = _platform.OpenSaves();
        var settingsStore = new JsonFileStore<GameSettings>(
            saves, "settings.json",
            settings => settings.Sanitize(LanguageCatalog.Codes));
        var settings = settingsStore.Load();

        // A new player, or a save with a control this system does not have.
        if (settings.Language is null || !_platform.ControlSchemes.Contains(settings.Control))
        {
            settings.Control = _platform.DefaultControl;
        }

        var campaignStore = new JsonFileStore<CampaignProgress>(
            saves, "campaign.json",
            progress => progress.Sanitize());
        var campaign = campaignStore.Load();

        // A new campaign already has a seed. Saving it now keeps the maps even if the first run is abandoned.
        campaignStore.Save(campaign);

        var initialLanguage = settings.Language ?? LanguageCatalog.FromCulture(CultureInfo.CurrentUICulture).Code;
        var localizer = Localizer.Load(
            code => TitleContainer.OpenStream(Path.Combine(Content.RootDirectory, "Lang", $"{code}.json")),
            initialLanguage);

        _audio = new AudioService();
        _audio.ApplySettings(settings);
        _music = new MusicService();
        _music.ApplySettings(settings);

        _renderer = new Renderer(GraphicsDevice, Content, GameInfo.VirtualWidth, GameInfo.VirtualHeight, ThemeCatalog.Get(settings.Theme));
        _scenes = new SceneManager();
        _services = new GameServices(this, _platform, settings, settingsStore, campaign, campaignStore, localizer, _audio, _music, _renderer, _input, _scenes);

        if (settings.Fullscreen)
        {
            SetFullscreen(true);
        }

        // First launch (no saved language) starts on the language screen.
        _scenes.Switch(settings.Language is null
            ? new LanguageSelectScene(_services)
            : new MainMenuScene(_services));

        if (saves.IsTemporary)
        {
            // Long enough to be read: this one is about losing progress.
            ShowToast(localizer.Get("saves.temporary"), WarningSeconds);
        }
    }

    /// <summary>Releases what LoadContent created.</summary>
    protected override void UnloadContent()
    {
        // First, so a recording in progress is finished while the renderer still exists.
        _capture?.Dispose();
        _renderer.Dispose();
        _music.Dispose();
        _audio.Dispose();
        base.UnloadContent();
    }

    /// <summary>The game lost focus: a phone call, another tab, another window.</summary>
    /// <param name="sender">Unused.</param>
    /// <param name="args">Unused.</param>
    protected override void OnDeactivated(object sender, EventArgs args)
    {
        base.OnDeactivated(sender, args);

        // It can happen while the game is still loading.
        if (_platform.PausesInBackground && _scenes?.Current is PlayScene run)
        {
            run.Pause();
        }
    }

    /// <summary>One logic step: read input, update the scene and the music.</summary>
    /// <param name="gameTime">Time since the previous update.</param>
    protected override void Update(GameTime gameTime)
    {
        var deltaSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _input.Update(IsActive, _renderer.ScreenToVirtual);

        if (_platform.HasWindow && _input.FullscreenToggle)
        {
            _services.SetFullscreen(!_services.Settings.Fullscreen);
        }

        // The frame is only complete after Draw, so the screenshot is taken there.
        if (_capture is not null && _input.Screenshot)
        {
            _screenshotRequested = true;
        }

        if (_capture is not null && _input.ToggleRecording)
        {
            ToggleRecording(_capture);
        }

        _toastSeconds = MathF.Max(0f, _toastSeconds - deltaSeconds);
        _scenes.Update(deltaSeconds);
        _music.Update(deltaSeconds, _scenes.Current?.PlaysMenuMusic ?? true);
        base.Update(gameTime);
    }

    /// <summary>Draws the current scene.</summary>
    /// <param name="gameTime">Time since the previous draw.</param>
    protected override void Draw(GameTime gameTime)
    {
        _renderer.BeginFrame();
        _scenes.Draw(_renderer);
        _renderer.EndFrame();

        if (_screenshotRequested && _capture is not null)
        {
            _screenshotRequested = false;
            ShowToast(_services.Localizer.Get(_capture.SaveScreenshot(_renderer)
                ? "capture.screenshotSaved"
                : "capture.failed"));
        }

        if (_capture is { IsRecording: true })
        {
            if (_capture.WriteFrame(_renderer))
            {
                // Blinks once per second of video.
                _renderer.DrawRecordingIndicator(_capture.Elapsed.TotalSeconds % 1d < 0.5d);
            }
            else
            {
                InactiveSleepTime = DefaultInactiveSleepTime;
                ShowToast(_services.Localizer.Get("capture.failed"));
            }
        }

        if (_toastSeconds > 0f)
        {
            _renderer.DrawToast(_toastText, MathF.Min(1f, _toastSeconds / ToastFadeSeconds));
        }

        base.Draw(gameTime);
    }

    /// <summary>Starts or stops the video recording (F3).</summary>
    /// <param name="capture">Capture of this platform.</param>
    private void ToggleRecording(IFrameCapture capture)
    {
        var text = _services.Localizer;

        if (capture.IsRecording)
        {
            var saved = capture.StopRecording();
            InactiveSleepTime = DefaultInactiveSleepTime;
            ShowToast(text.Get(saved ? "capture.videoSaved" : "capture.failed"));
            return;
        }

        switch (capture.TryStartRecording())
        {
            case RecordingStart.Started:
                // MonoGame sleeps between frames while the window is in the background, which would
                // drop frames and make the video play too fast. Recording keeps the full rate.
                InactiveSleepTime = TimeSpan.Zero;
                ShowToast(text.Get("capture.recordingStarted"));
                break;
            case RecordingStart.FfmpegNotFound:
                ShowToast(text.Get("capture.ffmpegMissing"));
                break;
            default:
                ShowToast(text.Get("capture.failed"));
                break;
        }
    }

    /// <summary>Shows a short message at the bottom of the window.</summary>
    /// <param name="message">Already translated text.</param>
    /// <param name="seconds">How long it stays on screen.</param>
    private void ShowToast(string message, float seconds = ToastSeconds)
    {
        _toastText = message;
        _toastSeconds = seconds;
    }

    /// <summary>Keeps the back buffer the same size as the window when the player resizes it.</summary>
    private void OnClientSizeChanged(object? sender, EventArgs e)
    {
        if (_applyingGraphicsChanges || _graphics.IsFullScreen)
        {
            return;
        }

        var bounds = Window.ClientBounds;
        if (bounds.Width <= 0 || bounds.Height <= 0
            || (bounds.Width == _graphics.PreferredBackBufferWidth && bounds.Height == _graphics.PreferredBackBufferHeight))
        {
            return;
        }

        _applyingGraphicsChanges = true;
        _graphics.PreferredBackBufferWidth = bounds.Width;
        _graphics.PreferredBackBufferHeight = bounds.Height;
        _graphics.ApplyChanges();
        _applyingGraphicsChanges = false;
    }
}

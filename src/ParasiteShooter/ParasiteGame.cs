using System;
using System.Globalization;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ParasiteShooter.Audio;
using ParasiteShooter.Core.Evolution;
using ParasiteShooter.Input;
using ParasiteShooter.Localization;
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
    private readonly VideoRecorder _recorder = new(GameInfo.VirtualWidth, GameInfo.VirtualHeight, FramesPerSecond);
    private readonly string _screenshotFolder = CaptureFiles.ScreenshotFolder();
    private readonly string _videoFolder = CaptureFiles.VideoFolder();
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
    public ParasiteGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = GameInfo.VirtualWidth,
            PreferredBackBufferHeight = GameInfo.VirtualHeight,
            SynchronizeWithVerticalRetrace = true,
        };

        Content.RootDirectory = "Content";
        IsMouseVisible = true;

        // Fixed 60 Hz logic step: keeps the simulation deterministic.
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1d / FramesPerSecond);

        Window.Title = "Parasite Shooter";
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += OnClientSizeChanged;
    }

    /// <summary>Switches between a window and borderless fullscreen.</summary>
    /// <param name="fullscreen">True for fullscreen.</param>
    public void SetFullscreen(bool fullscreen)
    {
        if (_graphics.IsFullScreen == fullscreen)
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
        var saves = SaveFolder.Find();
        var settingsStore = new JsonFileStore<GameSettings>(
            saves.PathOf("settings.json"),
            settings => settings.Sanitize(LanguageCatalog.Codes));
        var settings = settingsStore.Load();

        var campaignStore = new JsonFileStore<CampaignProgress>(
            saves.PathOf("campaign.json"),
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
        _services = new GameServices(this, settings, settingsStore, campaign, campaignStore, localizer, _audio, _music, _renderer, _input, _scenes);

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
        _recorder.Dispose();
        _renderer.Dispose();
        _music.Dispose();
        _audio.Dispose();
        base.UnloadContent();
    }

    /// <summary>One logic step: read input, update the scene and the music.</summary>
    /// <param name="gameTime">Time since the previous update.</param>
    protected override void Update(GameTime gameTime)
    {
        var deltaSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _input.Update(IsActive, _renderer.ScreenToVirtual);

        if (_input.FullscreenToggle)
        {
            _services.SetFullscreen(!_services.Settings.Fullscreen);
        }

        // The frame is only complete after Draw, so the screenshot is taken there.
        if (_input.Screenshot)
        {
            _screenshotRequested = true;
        }

        if (_input.ToggleRecording)
        {
            ToggleRecording();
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

        if (_screenshotRequested)
        {
            _screenshotRequested = false;
            var path = Screenshot.Save(_renderer, _screenshotFolder);
            ShowToast(path is null
                ? _services.Localizer.Get("capture.failed")
                : _services.Localizer.Get("capture.screenshotSaved"));
        }

        if (_recorder.IsRecording)
        {
            if (_recorder.WriteFrame(_renderer))
            {
                // Blinks once per second of video.
                _renderer.DrawRecordingIndicator(_recorder.Elapsed.TotalSeconds % 1d < 0.5d);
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
    private void ToggleRecording()
    {
        var text = _services.Localizer;

        if (_recorder.IsRecording)
        {
            var saved = _recorder.Stop();
            InactiveSleepTime = DefaultInactiveSleepTime;
            ShowToast(text.Get(saved ? "capture.videoSaved" : "capture.failed"));
            return;
        }

        switch (_recorder.TryStart(_videoFolder))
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

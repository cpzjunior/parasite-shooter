using System;
using Microsoft.Xna.Framework;
using ParasiteShooter.Audio;
using ParasiteShooter.Core.Evolution;
using ParasiteShooter.Input;
using ParasiteShooter.Localization;
using ParasiteShooter.Platform;
using ParasiteShooter.Rendering;
using ParasiteShooter.Settings;

namespace ParasiteShooter.Scenes;

/// <summary>
/// Everything a scene may use, created once in <see cref="ParasiteGame"/> (the composition root).
/// Scenes receive this object instead of reaching for globals, which keeps dependencies visible.
/// Methods that change settings also apply and save them, so scenes stay simple.
/// </summary>
public sealed class GameServices
{
    private readonly ParasiteGame _game;
    private readonly JsonFileStore<GameSettings> _settingsStore;
    private readonly JsonFileStore<CampaignProgress> _campaignStore;

    /// <summary>Wires the services together.</summary>
    /// <param name="game">The MonoGame game (window, fullscreen, exit).</param>
    /// <param name="platform">What this system can do.</param>
    /// <param name="settings">Loaded settings.</param>
    /// <param name="settingsStore">Persists the settings.</param>
    /// <param name="campaign">Loaded campaign progress.</param>
    /// <param name="campaignStore">Persists the campaign progress.</param>
    /// <param name="localizer">Translations.</param>
    /// <param name="audio">Sound effects.</param>
    /// <param name="music">Menu music.</param>
    /// <param name="renderer">Drawing.</param>
    /// <param name="input">Input snapshot.</param>
    /// <param name="scenes">Scene state machine.</param>
    public GameServices(
        ParasiteGame game,
        IGamePlatform platform,
        GameSettings settings,
        JsonFileStore<GameSettings> settingsStore,
        CampaignProgress campaign,
        JsonFileStore<CampaignProgress> campaignStore,
        Localizer localizer,
        AudioService audio,
        MusicService music,
        Renderer renderer,
        InputState input,
        SceneManager scenes)
    {
        _game = game;
        Platform = platform;
        _settingsStore = settingsStore;
        _campaignStore = campaignStore;
        Settings = settings;
        Campaign = campaign;
        Localizer = localizer;
        Audio = audio;
        Music = music;
        Renderer = renderer;
        Input = input;
        Scenes = scenes;
        Backdrop = new Backdrop(renderer.Width, renderer.Height);

        if (platform.DefaultControl == ControlScheme.Touch)
        {
            input.ExpectTouch();
        }
    }

    /// <summary>What this system can do.</summary>
    public IGamePlatform Platform { get; }

    /// <summary>Player preferences.</summary>
    public GameSettings Settings { get; }

    /// <summary>Campaign progress.</summary>
    public CampaignProgress Campaign { get; }

    /// <summary>Translations.</summary>
    public Localizer Localizer { get; }

    /// <summary>Sound effects.</summary>
    public AudioService Audio { get; }

    /// <summary>Menu music.</summary>
    public MusicService Music { get; }

    /// <summary>Drawing.</summary>
    public Renderer Renderer { get; }

    /// <summary>Input snapshot.</summary>
    public InputState Input { get; }

    /// <summary>Scene state machine.</summary>
    public SceneManager Scenes { get; }

    /// <summary>Animated background shared by the menus, so it doesn't restart between screens.</summary>
    public Backdrop Backdrop { get; }

    /// <summary>Color of the parasite.</summary>
    public Color PlayerColor => ParasiteColors.Get(Settings.ParasiteColor);

    /// <summary>A random seed for a new run.</summary>
    public static int NewSeed() => Random.Shared.Next();

    /// <summary>
    /// A hint about which key to press, or its touch version ("tap...") while the player is
    /// using a finger.
    /// </summary>
    /// <param name="key">Translation key; the touch version is <c>key.touch</c>.</param>
    public string Hint(string key) => Localizer.Get(Input.UsingTouch ? key + ".touch" : key);

    /// <summary>Changes the language and saves it.</summary>
    /// <param name="languageCode">Culture code.</param>
    public void SetLanguage(string languageCode)
    {
        Settings.Language = languageCode;
        Localizer.SetLanguage(languageCode);
        SaveSettings();
    }

    /// <summary>Changes the three volumes, applies and saves them.</summary>
    /// <param name="master">Overall volume.</param>
    /// <param name="music">Music volume.</param>
    /// <param name="sfx">Effects volume.</param>
    public void SetVolumes(int master, int music, int sfx)
    {
        Settings.MasterVolume = Math.Clamp(master, 0, GameSettings.MaxVolume);
        Settings.MusicVolume = Math.Clamp(music, 0, GameSettings.MaxVolume);
        Settings.SfxVolume = Math.Clamp(sfx, 0, GameSettings.MaxVolume);
        Audio.ApplySettings(Settings);
        Music.ApplySettings(Settings);
        SaveSettings();
    }

    /// <summary>Changes the control scheme and saves it.</summary>
    /// <param name="scheme">New device.</param>
    public void SetControl(ControlScheme scheme)
    {
        Settings.Control = scheme;
        SaveSettings();
    }

    /// <summary>Changes the theme, applies and saves it.</summary>
    /// <param name="theme">New theme.</param>
    public void SetTheme(ThemeId theme)
    {
        Settings.Theme = theme;
        Renderer.Theme = ThemeCatalog.Get(theme);
        SaveSettings();
    }

    /// <summary>Changes the parasite color and saves it.</summary>
    /// <param name="color">New color.</param>
    public void SetParasiteColor(ParasiteColor color)
    {
        Settings.ParasiteColor = color;
        SaveSettings();
    }

    /// <summary>Turns motion effects on or off and saves it.</summary>
    /// <param name="enabled">True to enable screen shake.</param>
    public void SetVisualEffects(bool enabled)
    {
        Settings.VisualEffects = enabled;
        SaveSettings();
    }

    /// <summary>Switches between window and fullscreen and saves it.</summary>
    /// <param name="fullscreen">True for fullscreen.</param>
    public void SetFullscreen(bool fullscreen)
    {
        Settings.Fullscreen = fullscreen;
        _game.SetFullscreen(fullscreen);
        SaveSettings();
    }

    /// <summary>Saves the current settings.</summary>
    public void SaveSettings() => _settingsStore.Save(Settings);

    /// <summary>Saves the campaign progress.</summary>
    public void SaveCampaign() => _campaignStore.Save(Campaign);

    /// <summary>Shows or hides the mouse cursor.</summary>
    /// <param name="visible">True to show it.</param>
    public void SetMouseVisible(bool visible) => _game.IsMouseVisible = visible;

    /// <summary>Closes the game.</summary>
    public void Quit() => Platform.Quit(_game);
}

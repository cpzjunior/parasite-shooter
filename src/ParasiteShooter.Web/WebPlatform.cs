using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ParasiteShooter.Platform;
using ParasiteShooter.Rendering;
using ParasiteShooter.Settings;

namespace ParasiteShooter.Browser;

/// <summary>The browser: no files, no "quit", and either a mouse or a finger.</summary>
[SupportedOSPlatform("browser")]
internal sealed class WebPlatform : IGamePlatform
{
    private readonly bool _hasTouch = Page.HasTouch();

    /// <inheritdoc />
    public bool CanQuit => false;

    /// <inheritdoc />
    public bool AsksBeforeQuitting => false;

    /// <summary>Never called: the player closes the tab.</summary>
    /// <param name="game">The running game.</param>
    public void Quit(Game game)
    {
    }

    /// <summary>False: the page sets the size of the game, and its button (or F11) makes it fullscreen.</summary>
    public bool HasWindow => false;

    /// <inheritdoc />
    public bool PausesInBackground => true;

    /// <inheritdoc />
    public IReadOnlyList<ControlScheme> ControlSchemes { get; } = Enum.GetValues<ControlScheme>();

    /// <inheritdoc />
    public ControlScheme DefaultControl => _hasTouch ? ControlScheme.Touch : ControlScheme.KeyboardMouse;

    /// <inheritdoc />
    public void SetUpScreen(GraphicsDeviceManager graphics)
    {
        graphics.PreferredBackBufferWidth = GameInfo.VirtualWidth;
        graphics.PreferredBackBufferHeight = GameInfo.VirtualHeight;
    }

    /// <inheritdoc />
    public ISaveStorage OpenSaves() => new BrowserSaves();

    /// <inheritdoc />
    public IFrameCapture? CreateCapture(int width, int height, int framesPerSecond) => null;
}

/// <summary>Saves in the browser's localStorage: they stay in this browser, for this site only.</summary>
[SupportedOSPlatform("browser")]
internal sealed class BrowserSaves : ISaveStorage
{
    /// <summary>Used when the browser refuses to store (some private windows and embedded pages).</summary>
    private readonly Dictionary<string, string> _memory = new();

    /// <inheritdoc />
    public bool IsTemporary { get; } = !Page.CanStore();

    /// <inheritdoc />
    public string? Read(string name) => _memory.GetValueOrDefault(name) ?? Page.Read(name);

    /// <inheritdoc />
    public void Write(string name, string text)
    {
        if (!Page.Write(name, text))
        {
            _memory[name] = text;
        }
    }
}

/// <summary>JavaScript functions that wwwroot/index.html defines for the game.</summary>
[SupportedOSPlatform("browser")]
internal static partial class Page
{
    /// <summary>True on phones and tablets, where the finger is the main pointer.</summary>
    [JSImport("globalThis.parasiteShooter.hasTouch")]
    internal static partial bool HasTouch();

    /// <summary>False if the browser refuses to store anything.</summary>
    [JSImport("globalThis.parasiteShooter.canStore")]
    internal static partial bool CanStore();

    /// <summary>Reads a save, or returns null.</summary>
    /// <param name="name">Name of the save.</param>
    [JSImport("globalThis.parasiteShooter.read")]
    internal static partial string? Read(string name);

    /// <summary>Writes a save.</summary>
    /// <param name="name">Name of the save.</param>
    /// <param name="text">Content.</param>
    /// <returns>False if the browser refused.</returns>
    [JSImport("globalThis.parasiteShooter.write")]
    internal static partial bool Write(string name, string text);
}

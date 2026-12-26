using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ParasiteShooter.Rendering;
using ParasiteShooter.Settings;

namespace ParasiteShooter.Platform;

/// <summary>
/// Everything that differs between desktop, browser and phone. The game asks questions
/// ("can I quit?") instead of checking which system it runs on, so a new platform is one new
/// class in its own project and no new <c>if</c> here.
/// </summary>
public interface IGamePlatform
{
    /// <summary>True if the game may close itself. A browser tab cannot.</summary>
    bool CanQuit { get; }

    /// <summary>True if the game must ask before closing. On a phone, closing at once looks like a crash.</summary>
    bool AsksBeforeQuitting { get; }

    /// <summary>Closes the game. Only called if <see cref="CanQuit"/>.</summary>
    /// <param name="game">The running game.</param>
    void Quit(Game game);

    /// <summary>True if the game runs in a window that the player can resize or make fullscreen.</summary>
    bool HasWindow { get; }

    /// <summary>True if a run must pause when the game loses focus (a phone call, another tab).</summary>
    bool PausesInBackground { get; }

    /// <summary>Control schemes offered in the options, in menu order.</summary>
    IReadOnlyList<ControlScheme> ControlSchemes { get; }

    /// <summary>Control scheme of a new player.</summary>
    ControlScheme DefaultControl { get; }

    /// <summary>Chooses the initial size and mode of the screen. The renderer adds bars to keep 16:9.</summary>
    /// <param name="graphics">Graphics settings, before the first frame.</param>
    void SetUpScreen(GraphicsDeviceManager graphics);

    /// <summary>Opens the place where settings and progress are kept.</summary>
    ISaveStorage OpenSaves();

    /// <summary>Creates the screenshot and video capture, or returns null where files cannot be saved.</summary>
    /// <param name="width">Frame width.</param>
    /// <param name="height">Frame height.</param>
    /// <param name="framesPerSecond">Frame rate of the videos.</param>
    IFrameCapture? CreateCapture(int width, int height, int framesPerSecond);
}

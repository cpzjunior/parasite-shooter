using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ParasiteShooter.Platform;
using ParasiteShooter.Rendering;
using ParasiteShooter.Settings;

namespace ParasiteShooter.Droid;

/// <summary>Phones and tablets: fullscreen, a finger or a gamepad, and an on-screen keyboard.</summary>
internal sealed class AndroidPlatform : IGamePlatform
{
    /// <inheritdoc />
    public bool CanQuit => true;

    /// <inheritdoc />
    public bool AsksBeforeQuitting => true;

    /// <summary>
    /// MonoGame's <c>Exit</c> only sends the game to the background here. This closes it: it leaves
    /// the list of recent apps, and its process ends. Nothing is lost, as every change is saved at once.
    /// </summary>
    /// <param name="game">The running game.</param>
    public void Quit(Game game)
    {
        Game.Activity.FinishAndRemoveTask();
        Android.OS.Process.KillProcess(Android.OS.Process.MyPid());
    }

    /// <inheritdoc />
    public bool HasWindow => false;

    /// <inheritdoc />
    public bool PausesInBackground => true;

    /// <inheritdoc />
    public IReadOnlyList<ControlScheme> ControlSchemes { get; } = new[] { ControlScheme.Touch, ControlScheme.Gamepad };

    /// <inheritdoc />
    public ControlScheme DefaultControl => ControlScheme.Touch;

    /// <summary>The size is left alone: MonoGame starts with the size of the screen.</summary>
    /// <param name="graphics">Graphics settings, before the first frame.</param>
    public void SetUpScreen(GraphicsDeviceManager graphics)
    {
        graphics.IsFullScreen = true;
        graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;
    }

    /// <summary>Files in the app's private folder; Android deletes them when the app is uninstalled.</summary>
    public ISaveStorage OpenSaves() => new FileSaves(SaveFolder.Find());

    /// <inheritdoc />
    public IFrameCapture? CreateCapture(int width, int height, int framesPerSecond) => null;
}

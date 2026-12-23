using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace ParasiteShooter.Input;

/// <summary>
/// Snapshot of keyboard, mouse and gamepad for the current and the previous frame.
/// Comparing both frames tells "just pressed" apart from "being held".
/// It also exposes game-level actions (MenuUp, Confirm, Pause...), so scenes never check
/// raw keys and remapping controls later only touches this class.
/// </summary>
public sealed class InputState
{
    private KeyboardState _keyboard;
    private KeyboardState _previousKeyboard;
    private MouseState _mouse;
    private MouseState _previousMouse;
    private GamePadState _pad;
    private GamePadState _previousPad;

    /// <summary>Mouse position in virtual-screen coordinates (1280x720).</summary>
    public Vector2 MousePosition { get; private set; }

    /// <summary>True if the mouse moved since the previous frame.</summary>
    public bool MouseMoved { get; private set; }

    /// <summary>Current gamepad state (player one).</summary>
    public GamePadState Pad => _pad;

    /// <summary>True if a gamepad is plugged in.</summary>
    public bool IsGamePadConnected => _pad.IsConnected;

    /// <summary>Left mouse button went down this frame.</summary>
    public bool LeftClicked =>
        _mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;

    /// <summary>True while the left mouse button is held.</summary>
    public bool LeftHeld => _mouse.LeftButton == ButtonState.Pressed;

    /// <summary>Mouse wheel movement this frame (positive = up).</summary>
    public int ScrollDelta => _mouse.ScrollWheelValue - _previousMouse.ScrollWheelValue;

    /// <summary>Up in menus: arrow, W, D-pad or stick.</summary>
    public bool MenuUp =>
        Pressed(Keys.Up) || Pressed(Keys.W) || Pressed(Buttons.DPadUp) || Pressed(Buttons.LeftThumbstickUp);

    /// <summary>Down in menus: arrow, S, D-pad or stick.</summary>
    public bool MenuDown =>
        Pressed(Keys.Down) || Pressed(Keys.S) || Pressed(Buttons.DPadDown) || Pressed(Buttons.LeftThumbstickDown);

    /// <summary>Decrease a value in menus.</summary>
    public bool MenuLeft => Pressed(Keys.Left) || Pressed(Keys.A) || Pressed(Buttons.DPadLeft) || Pressed(Buttons.LeftThumbstickLeft);

    /// <summary>Increase a value in menus.</summary>
    public bool MenuRight => Pressed(Keys.Right) || Pressed(Keys.D) || Pressed(Buttons.DPadRight) || Pressed(Buttons.LeftThumbstickRight);

    /// <summary>Confirm: Enter, Space or the A button.</summary>
    public bool Confirm => Pressed(Keys.Enter) || Pressed(Keys.Space) || Pressed(Buttons.A);

    /// <summary>Go back: Esc or the B / Back buttons.</summary>
    public bool Back => Pressed(Keys.Escape) || Pressed(Buttons.B) || Pressed(Buttons.Back);

    /// <summary>Pause a run: Esc, P or Start.</summary>
    public bool Pause => Pressed(Keys.Escape) || Pressed(Keys.P) || Pressed(Buttons.Start);

    /// <summary>Debug only: win the current run (F9).</summary>
    public bool DebugForceWin => Pressed(Keys.F9);

    /// <summary>Debug only: lose the current run (F10).</summary>
    public bool DebugForceLoss => Pressed(Keys.F10);

    /// <summary>Save a screenshot of the game screen: F2.</summary>
    public bool Screenshot => Pressed(Keys.F2);

    /// <summary>Start or stop recording a video of the game screen: F3.</summary>
    public bool ToggleRecording => Pressed(Keys.F3);

    /// <summary>Toggle fullscreen: F11 or Alt+Enter.</summary>
    public bool FullscreenToggle =>
        Pressed(Keys.F11) || ((IsDown(Keys.LeftAlt) || IsDown(Keys.RightAlt)) && Pressed(Keys.Enter));

    /// <summary>Reads the devices. Called once per frame, before the scenes update.</summary>
    /// <param name="windowIsActive">False while the window is in the background: input is then ignored.</param>
    /// <param name="screenToVirtual">Converts window pixels to virtual-screen coordinates.</param>
    public void Update(bool windowIsActive, Func<Point, Vector2> screenToVirtual)
    {
        _previousKeyboard = _keyboard;
        _previousMouse = _mouse;
        _previousPad = _pad;

        if (windowIsActive)
        {
            _keyboard = Keyboard.GetState();
            _mouse = Mouse.GetState();
            _pad = GamePad.GetState(PlayerIndex.One);
        }
        else
        {
            _keyboard = default;
            _pad = default;
        }

        var position = screenToVirtual(_mouse.Position);
        MouseMoved = position != MousePosition;
        MousePosition = position;
    }

    /// <summary>True while a key is held.</summary>
    /// <param name="key">The key.</param>
    public bool IsDown(Keys key) => _keyboard.IsKeyDown(key);

    /// <summary>True while a gamepad button is held.</summary>
    /// <param name="button">The button.</param>
    public bool IsDown(Buttons button) => _pad.IsButtonDown(button);

    /// <summary>True only on the frame a key goes down.</summary>
    /// <param name="key">The key.</param>
    public bool Pressed(Keys key) => _keyboard.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key);

    /// <summary>True only on the frame a gamepad button goes down.</summary>
    /// <param name="button">The button.</param>
    public bool Pressed(Buttons button) => _pad.IsButtonDown(button) && !_previousPad.IsButtonDown(button);
}

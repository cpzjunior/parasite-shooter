using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace ParasiteShooter.Input;

/// <summary>
/// Snapshot of keyboard, mouse and gamepad for the current and the previous frame.
/// Comparing both frames tells "just pressed" apart from "being held".
/// It also exposes game-level actions (MenuUp, Confirm, Pause...), so scenes never check
/// raw keys and remapping controls later only touches this class.
/// </summary>
public sealed class InputState
{
    /// <summary>
    /// Systems also report a finger as a mouse, some of them only after it leaves the screen.
    /// The mouse is ignored this long after a touch (half a second), or a tap would count twice.
    /// </summary>
    private const int MouseSilenceFrames = 30;

    private KeyboardState _keyboard;
    private KeyboardState _previousKeyboard;
    private MouseState _mouse;
    private MouseState _previousMouse;
    private readonly List<TouchPoint> _touches = new();
    private MouseState _rawMouse;
    private bool _tapped;
    private int _framesSinceTouch = MouseSilenceFrames;
    private GamePadState _pad;
    private GamePadState _previousPad;

    /// <summary>Fingers on the screen, in virtual-screen coordinates.</summary>
    public IReadOnlyList<TouchPoint> Touches => _touches;

    /// <summary>True while the player uses a finger: until the mouse, the keyboard or the gamepad is used.</summary>
    public bool UsingTouch { get; private set; }

    /// <summary>Mouse (or finger) position in virtual-screen coordinates (1280x720).</summary>
    public Vector2 MousePosition { get; private set; }

    /// <summary>True if the mouse moved since the previous frame.</summary>
    public bool MouseMoved { get; private set; }

    /// <summary>Current gamepad state (player one).</summary>
    public GamePadState Pad => _pad;

    /// <summary>True if a gamepad is plugged in.</summary>
    public bool IsGamePadConnected => _pad.IsConnected;

    /// <summary>Left mouse button (or a finger) went down this frame.</summary>
    public bool LeftClicked => _tapped ||
        (_mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released);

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

    /// <summary>Pause a run: Esc, P, Start or the "back" of a phone.</summary>
    public bool Pause => Pressed(Keys.Escape) || Pressed(Keys.P) || Pressed(Buttons.Start) || (UsingTouch && Pressed(Buttons.Back));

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

    /// <summary>Starts in touch mode, on systems where a finger is the usual control.</summary>
    public void ExpectTouch() => UsingTouch = true;

    /// <summary>Reads the devices. Called once per frame, before the scenes update.</summary>
    /// <param name="windowIsActive">False while the window is in the background: input is then ignored.</param>
    /// <param name="screenToVirtual">Converts window pixels to virtual-screen coordinates.</param>
    public void Update(bool windowIsActive, Func<Point, Vector2> screenToVirtual)
    {
        _previousKeyboard = _keyboard;
        _previousMouse = _mouse;
        _previousPad = _pad;
        ReadTouches(windowIsActive, screenToVirtual);

        if (windowIsActive)
        {
            _keyboard = Keyboard.GetState();
            ReadMouse();
            _pad = GamePad.GetState(PlayerIndex.One);
        }
        else
        {
            _keyboard = default;
            _pad = default;
        }

        // The "back" of a phone arrives as a gamepad button, but there is no gamepad.
        var padUsed = _pad.DPad != default || (_pad.Buttons != default && !_pad.IsButtonDown(Buttons.Back));
        if (_keyboard.GetPressedKeyCount() > 0 || padUsed)
        {
            UsingTouch = false;
        }

        var position = _touches.Count > 0 ? _touches[0].Position
            : UsingTouch ? MousePosition
            : screenToVirtual(_mouse.Position);
        MouseMoved = position != MousePosition;
        MousePosition = position;
    }
    /// <summary>Reads the fingers. Only the ones that are down matter; a lifted finger just disappears.</summary>
    private void ReadTouches(bool windowIsActive, Func<Point, Vector2> screenToVirtual)
    {
        _touches.Clear();
        _tapped = false;
        _framesSinceTouch = Math.Min(_framesSinceTouch + 1, MouseSilenceFrames);

        // Read even in the background, so an old touch does not show up later as a new one.
        var state = TouchPanel.GetState();
        if (!windowIsActive)
        {
            return;
        }

        foreach (var touch in state)
        {
            if (touch.State is TouchLocationState.Pressed or TouchLocationState.Moved)
            {
                var started = touch.State == TouchLocationState.Pressed;
                _touches.Add(new TouchPoint(touch.Id, started, screenToVirtual(touch.Position.ToPoint())));
                _tapped |= started && _touches.Count == 1;
            }
        }

        if (_touches.Count > 0)
        {
            UsingTouch = true;
            _framesSinceTouch = 0;
        }
    }

    /// <summary>Reads the mouse, unless what it reports is really a finger.</summary>
    private void ReadMouse()
    {
        var raw = Mouse.GetState();
        var changed = raw != _rawMouse;
        _rawMouse = raw;

        if (_framesSinceTouch < MouseSilenceFrames)
        {
            _mouse = default;
            return;
        }

        _mouse = raw;
        UsingTouch &= !changed;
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

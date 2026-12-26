using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ParasiteShooter.Input;

namespace ParasiteShooter.Rendering;

/// <summary>Buttons that menus show on the screen for fingers, like the ones of an arcade cabinet.</summary>
public enum MenuButton
{
    /// <summary>Previous row.</summary>
    Up,

    /// <summary>Next row.</summary>
    Down,

    /// <summary>Previous value of the row.</summary>
    Left,

    /// <summary>Next value of the row.</summary>
    Right,

    /// <summary>Choose the row.</summary>
    Confirm,

    /// <summary>Leave the screen.</summary>
    Back,
}

/// <summary>
/// Where the on-screen buttons of the touch controls sit, on the 1280x720 virtual screen.
/// Shared by the drawing and the input, so what is seen is what is touched.
/// </summary>
public static class TouchLayout
{
    /// <summary>Center of the pause button: at the top, between the health and the map.</summary>
    public static readonly Vector2 Pause = new(640f, 42f);

    /// <summary>Drawn radius of the pause button.</summary>
    public const float PauseRadius = 26f;

    /// <summary>Where the steering stick is drawn while nobody holds it: a reminder in the corner.</summary>
    public static readonly Vector2 MoveHome = new(104f, 596f);

    /// <summary>Where the aiming stick is drawn while nobody holds it.</summary>
    public static readonly Vector2 AimHome = new(1176f, 596f);

    /// <summary>Center of the directional pad of the menus: under the left thumb, beside the rows.</summary>
    public static readonly Vector2 MenuPad = new(106f, 420f);

    /// <summary>Drawn radius of the directional pad.</summary>
    public const float MenuPadRadius = 96f;

    /// <summary>Center of the button that chooses the row: under the right thumb.</summary>
    public static readonly Vector2 MenuConfirm = new(1174f, 450f);

    /// <summary>Drawn radius of the button that chooses the row.</summary>
    public const float MenuConfirmRadius = 70f;

    /// <summary>Center of the button that leaves the screen: above the other one, and smaller.</summary>
    public static readonly Vector2 MenuBack = new(1174f, 290f);

    /// <summary>Drawn radius of the button that leaves the screen.</summary>
    public const float MenuBackRadius = 46f;

    /// <summary>How far down the menu buttons go on screens with something to read above a menu at the bottom.</summary>
    public const float LowMenuShift = 176f;

    /// <summary>The middle of the pad has no direction, so an indecisive tap does nothing.</summary>
    private const float MenuPadDeadZone = 18f;

    /// <summary>Fingers are imprecise: buttons react a little outside their drawing.</summary>
    private const float Margin = 22f;

    /// <summary>True if a finger that lands here steers: the left half and the black bar beside it.</summary>
    /// <param name="point">Position on the virtual screen; negative on the black bar.</param>
    public static bool IsOnMoveSide(Vector2 point) => point.X < GameInfo.VirtualWidth / 2f && !IsOnPause(point);

    /// <summary>True if a finger that lands here aims: the right half, black bar included.</summary>
    /// <param name="point">Position on the virtual screen.</param>
    public static bool IsOnAimSide(Vector2 point) => point.X >= GameInfo.VirtualWidth / 2f && !IsOnPause(point);

    /// <summary>True if a point touches the pause button.</summary>
    /// <param name="point">Position on the virtual screen.</param>
    public static bool IsOnPause(Vector2 point) => Vector2.Distance(point, Pause) <= PauseRadius + Margin;

    /// <summary>The menu button that a finger has just pressed, or null.</summary>
    /// <param name="touches">Fingers currently on the screen.</param>
    /// <param name="shift">How far down the buttons are drawn (0 or <see cref="LowMenuShift"/>).</param>
    public static MenuButton? PressedMenuButton(IReadOnlyList<TouchPoint> touches, float shift = 0f)
    {
        foreach (var touch in touches)
        {
            if (touch.Started && MenuButtonAt(touch.Position - new Vector2(0f, shift)) is { } button)
            {
                return button;
            }
        }

        return null;
    }

    /// <summary>
    /// The menu button at a point, or null. The pad is one large circle: the direction is the
    /// side of its center that was touched, so there are no gaps between the arrows.
    /// </summary>
    /// <param name="point">Position on the virtual screen, for buttons that are not shifted.</param>
    public static MenuButton? MenuButtonAt(Vector2 point)
    {
        if (Vector2.Distance(point, MenuConfirm) <= MenuConfirmRadius + Margin)
        {
            return MenuButton.Confirm;
        }

        if (Vector2.Distance(point, MenuBack) <= MenuBackRadius + Margin)
        {
            return MenuButton.Back;
        }

        var side = point - MenuPad;
        if (side.Length() is < MenuPadDeadZone or > MenuPadRadius)
        {
            return null;
        }

        return MathF.Abs(side.X) > MathF.Abs(side.Y)
            ? side.X < 0f ? MenuButton.Left : MenuButton.Right
            : side.Y < 0f ? MenuButton.Up : MenuButton.Down;
    }
}

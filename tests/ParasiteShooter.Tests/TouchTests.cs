using System;
using ParasiteShooter.Input;
using ParasiteShooter.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace ParasiteShooter.Tests;

public class TouchStickTests
{
    private static readonly Vector2 Start = new(300f, 400f);

    private readonly TouchStick _stick = new(TouchLayout.IsOnMoveSide);

    private Vector2 Read(Vector2 position, bool started = false, int id = 1) =>
        _stick.Read(new[] { new TouchPoint(id, started, position) });

    [Fact]
    public void It_is_born_under_the_finger_and_a_trembling_finger_does_not_move()
    {
        Assert.Equal(Vector2.Zero, Read(Start, started: true));
        Assert.Equal(Start, _stick.Center);
        Assert.Equal(Vector2.Zero, Read(Start + new Vector2(10f, -8f)));
        Assert.Equal(new Vector2(0.5f, 0f), Read(Start + new Vector2(TouchStick.Radius / 2f, 0f)));
    }

    [Fact]
    public void Turning_back_answers_at_once_however_far_the_finger_went()
    {
        Read(Start, started: true);
        Assert.Equal(1f, Read(Start + new Vector2(250f, 0f)).X, 3);

        Assert.True(Read(Start + new Vector2(250f - TouchStick.Radius - TouchStick.DeadZone - 1f, 0f)).X < 0f);
    }

    [Fact]
    public void The_other_thumb_never_takes_it_and_it_ends_with_its_finger()
    {
        Read(TouchLayout.AimHome, started: true, id: 2);
        Assert.False(_stick.IsHeld);

        Read(Start, started: true);
        _stick.Read(new[] { new TouchPoint(2, true, TouchLayout.AimHome), new TouchPoint(1, false, Start + new Vector2(0f, 60f)) });
        Assert.True(_stick.IsHeld);

        Assert.Equal(Vector2.Zero, _stick.Read(Array.Empty<TouchPoint>()));
        Assert.False(_stick.IsHeld);
    }

    [Fact]
    public void Every_point_belongs_to_one_side_except_the_pause_button()
    {
        for (var x = -100f; x < 1380f; x += 20f)
        {
            for (var y = 0f; y < 720f; y += 20f)
            {
                var point = new Vector2(x, y);
                Assert.Equal(!TouchLayout.IsOnPause(point), TouchLayout.IsOnMoveSide(point) ^ TouchLayout.IsOnAimSide(point));
            }
        }
    }
}

public class TouchMenuButtonTests
{
    /// <summary>The widest menus go from here to 1280 minus here.</summary>
    private const float RowsStart = 210f;

    [Theory]
    [InlineData(0f, -60f, MenuButton.Up)]
    [InlineData(20f, 60f, MenuButton.Down)]
    [InlineData(-90f, 10f, MenuButton.Left)]
    [InlineData(40f, -30f, MenuButton.Right)]
    public void The_side_of_the_pad_gives_the_direction(float x, float y, MenuButton expected) =>
        Assert.Equal(expected, TouchLayout.MenuButtonAt(TouchLayout.MenuPad + new Vector2(x, y)));

    [Fact]
    public void The_middle_of_the_pad_and_the_rows_are_not_buttons()
    {
        Assert.Null(TouchLayout.MenuButtonAt(TouchLayout.MenuPad));
        for (var y = 0f; y < 720f; y += 4f)
        {
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(RowsStart, y)));
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(1280f - RowsStart, y)));
        }
    }

    [Fact]
    public void A_button_counts_once_per_press()
    {
        Assert.Equal(MenuButton.Confirm, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuConfirm) }));
        Assert.Equal(MenuButton.Back, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuBack) }));
        Assert.Null(TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, false, TouchLayout.MenuConfirm) }));
    }

    [Fact]
    public void Lowered_buttons_are_pressed_where_they_are_drawn()
    {
        var lowered = new[] { new TouchPoint(1, true, TouchLayout.MenuPad + new Vector2(0f, 60f + TouchLayout.LowMenuShift)) };

        Assert.Equal(MenuButton.Down, TouchLayout.PressedMenuButton(lowered, TouchLayout.LowMenuShift));
        Assert.True(TouchLayout.MenuPad.Y + TouchLayout.LowMenuShift + TouchLayout.MenuPadRadius <= 720f);
        Assert.True(TouchLayout.MenuConfirm.Y + TouchLayout.LowMenuShift + TouchLayout.MenuConfirmRadius <= 720f);
    }
}

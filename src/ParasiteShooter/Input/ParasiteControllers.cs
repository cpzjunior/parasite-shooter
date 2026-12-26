using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ParasiteShooter.Core;
using ParasiteShooter.Core.Controllers;
using ParasiteShooter.Rendering;
using ParasiteShooter.Settings;
using NVector2 = System.Numerics.Vector2;

namespace ParasiteShooter.Input;

/// <summary>Creates the controller that matches the player's chosen <see cref="ControlScheme"/>.</summary>
public static class ParasiteControllerFactory
{
    /// <summary>Returns a controller for a scheme.</summary>
    /// <param name="scheme">Chosen devices.</param>
    /// <param name="input">Shared input snapshot.</param>
    /// <param name="camera">Converts the mouse position into a place in the organ.</param>
    public static IParasiteController Create(ControlScheme scheme, InputState input, Camera camera) => scheme switch
    {
        ControlScheme.Keyboard => new KeyboardController(input),
        ControlScheme.Gamepad => new GamePadController(input),
        ControlScheme.Touch => new TouchController(input),
        _ => new KeyboardMouseController(input, camera),
    };
}

/// <summary>WASD or arrows move, the mouse aims, the left button (or Space) shoots while held.</summary>
public sealed class KeyboardMouseController : IParasiteController
{
    private readonly InputState _input;
    private readonly Camera _camera;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    /// <param name="camera">Converts the mouse position into a place in the organ.</param>
    public KeyboardMouseController(InputState input, Camera camera)
    {
        _input = input;
        _camera = camera;
    }

    /// <inheritdoc />
    public ParasiteCommand GetCommand(IWorldView world, float deltaSeconds) => new(
        ReadMovement(_input),
        _camera.ToWorld(_input.MousePosition) - world.Parasite.Position,
        _input.LeftHeld || _input.IsDown(Keys.Space));

    /// <summary>Direction of WASD and arrows; the simulation cuts diagonals to the normal speed.</summary>
    internal static NVector2 ReadMovement(InputState input)
    {
        var direction = NVector2.Zero;
        if (input.IsDown(Keys.W) || input.IsDown(Keys.Up))
        {
            direction.Y -= 1f;
        }

        if (input.IsDown(Keys.S) || input.IsDown(Keys.Down))
        {
            direction.Y += 1f;
        }

        if (input.IsDown(Keys.A) || input.IsDown(Keys.Left))
        {
            direction.X -= 1f;
        }

        if (input.IsDown(Keys.D) || input.IsDown(Keys.Right))
        {
            direction.X += 1f;
        }

        return direction;
    }
}

/// <summary>
/// WASD or arrows move; the nearest visible cell is aimed at and shot automatically, with
/// pauses to recover venom.
/// </summary>
public sealed class KeyboardController : IParasiteController
{
    private readonly TriggerRhythm _trigger = new();
    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public KeyboardController(InputState input)
    {
        _input = input;
    }

    /// <inheritdoc />
    public ParasiteCommand GetCommand(IWorldView world, float deltaSeconds)
    {
        var target = AutoAim.FindTarget(world);
        var aim = target is null ? NVector2.Zero : target.Position - world.Parasite.Position;
        return new ParasiteCommand(KeyboardMouseController.ReadMovement(_input), aim, _trigger.ShouldFire(world.Parasite) && target is not null);
    }
}

/// <summary>Twin sticks: the left one moves, the right one aims and shoots while pushed.</summary>
public sealed class GamePadController : IParasiteController
{
    private const float DeadZone = 0.2f;
    private const float FireZone = 0.4f;
    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public GamePadController(InputState input)
    {
        _input = input;
    }

    /// <inheritdoc />
    public ParasiteCommand GetCommand(IWorldView world, float deltaSeconds)
    {
        var sticks = _input.Pad.ThumbSticks;
        var aim = Read(sticks.Right.X, sticks.Right.Y);
        return new ParasiteCommand(Read(sticks.Left.X, sticks.Left.Y), aim, aim.Length() > FireZone);
    }

    /// <summary>Converts a stick to a direction, ignoring the small noise around its center.</summary>
    private static NVector2 Read(float x, float y)
    {
        // Stick Y is positive when pushed up; world Y grows downward.
        var stick = new NVector2(x, -y);
        var length = stick.Length();
        if (length < DeadZone)
        {
            return NVector2.Zero;
        }

        // Rescaled so movement starts smoothly right after the dead zone.
        return stick / length * MathF.Min(1f, (length - DeadZone) / (1f - DeadZone));
    }
}

/// <summary>
/// Two floating sticks. The left thumb steers; the right one aims and shoots while it pushes. With
/// no thumb on the right, aiming and shooting are automatic, as in the keyboard-only scheme, so
/// a new player only needs to steer. A right thumb that rests without pushing saves venom.
/// </summary>
public sealed class TouchController : IParasiteController
{
    private readonly TriggerRhythm _trigger = new();
    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public TouchController(InputState input)
    {
        _input = input;
    }

    /// <summary>The stick that steers, which is also drawn.</summary>
    public TouchStick Move { get; } = new(TouchLayout.IsOnMoveSide);

    /// <summary>The stick that aims, which is also drawn.</summary>
    public TouchStick Aim { get; } = new(TouchLayout.IsOnAimSide);

    /// <inheritdoc />
    public ParasiteCommand GetCommand(IWorldView world, float deltaSeconds) => Read(world, _input.Touches);

    /// <summary>Reads the fingers of one frame.</summary>
    /// <param name="world">The run.</param>
    /// <param name="touches">Fingers currently on the screen.</param>
    internal ParasiteCommand Read(IWorldView world, IReadOnlyList<TouchPoint> touches)
    {
        var move = Move.Read(touches);
        var aim = Aim.Read(touches);
        var isRested = _trigger.ShouldFire(world.Parasite);
        if (Aim.IsHeld)
        {
            return new ParasiteCommand(new NVector2(move.X, move.Y), new NVector2(aim.X, aim.Y), aim != Vector2.Zero);
        }

        var target = AutoAim.FindTarget(world);
        return new ParasiteCommand(
            new NVector2(move.X, move.Y),
            target is null ? NVector2.Zero : target.Position - world.Parasite.Position,
            isRested && target is not null);
    }
}

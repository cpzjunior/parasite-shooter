using System;
using Microsoft.Xna.Framework;
using NVector2 = System.Numerics.Vector2;

namespace ParasiteShooter.Rendering;

/// <summary>
/// The part of the organ shown on screen. It is the only place that converts between world
/// units (Core, System.Numerics) and the virtual screen (MonoGame).
/// </summary>
public sealed class Camera
{
    /// <summary>How fast the camera catches up; higher is stiffer.</summary>
    private const float Stiffness = 7f;

    private readonly Vector2 _screen;
    private readonly Vector2 _world;
    private Vector2 _topLeft;
    private Vector2 _shake;
    private float _shakeStrength;

    /// <summary>Creates a camera already centered on a position.</summary>
    /// <param name="screenWidth">Virtual screen width.</param>
    /// <param name="screenHeight">Virtual screen height.</param>
    /// <param name="worldSize">Size of the map.</param>
    /// <param name="focus">Position to show.</param>
    public Camera(int screenWidth, int screenHeight, NVector2 worldSize, NVector2 focus)
    {
        _screen = new Vector2(screenWidth, screenHeight);
        _world = new Vector2(worldSize.X, worldSize.Y);
        _topLeft = TopLeftFor(focus);
    }

    /// <summary>Follows a position smoothly and fades the shake.</summary>
    /// <param name="focus">Position to follow.</param>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(NVector2 focus, float deltaSeconds)
    {
        _topLeft = Vector2.Lerp(TopLeftFor(focus), _topLeft, MathF.Exp(-Stiffness * deltaSeconds));

        _shakeStrength *= MathF.Exp(-8f * deltaSeconds);
        var angle = Random.Shared.NextSingle() * MathF.Tau;
        _shake = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * _shakeStrength;
    }

    /// <summary>Shakes the picture; the strongest recent shake wins.</summary>
    /// <param name="strength">Distance in pixels.</param>
    public void Shake(float strength) => _shakeStrength = MathF.Max(_shakeStrength, strength);

    /// <summary>World position to screen position.</summary>
    /// <param name="world">World position.</param>
    public Vector2 ToScreen(NVector2 world) => new Vector2(world.X, world.Y) - _topLeft + _shake;

    /// <summary>Screen position to world position. Ignores the shake, so the aim never trembles.</summary>
    /// <param name="screen">Screen position, for example the mouse.</param>
    public NVector2 ToWorld(Vector2 screen) => new(screen.X + _topLeft.X, screen.Y + _topLeft.Y);

    /// <summary>True if a circle is at least partly on screen; the rest does not need to be drawn.</summary>
    /// <param name="world">Center in world units.</param>
    /// <param name="radius">Radius.</param>
    public bool IsVisible(NVector2 world, float radius)
    {
        var screen = ToScreen(world);
        return screen.X > -radius && screen.Y > -radius && screen.X < _screen.X + radius && screen.Y < _screen.Y + radius;
    }

    /// <summary>Corner that centers a position without showing anything outside the map.</summary>
    private Vector2 TopLeftFor(NVector2 focus) => Vector2.Clamp(
        new Vector2(focus.X, focus.Y) - _screen / 2f,
        Vector2.Zero,
        _world - _screen);
}

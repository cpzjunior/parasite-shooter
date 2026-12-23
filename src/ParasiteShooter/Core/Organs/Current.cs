using System;
using System.Numerics;

namespace ParasiteShooter.Core.Organs;

/// <summary>How the fluid inside an organ moves.</summary>
public enum CurrentKind
{
    /// <summary>Still fluid.</summary>
    None,

    /// <summary>Always the same direction, like blood in a vessel.</summary>
    Steady,

    /// <summary>Short pushes away from the center of the map, like a heartbeat.</summary>
    Pulse,

    /// <summary>Back and forth, like breathing.</summary>
    Breath,
}

/// <summary>
/// The current of an organ, described as data. It is a pure function of position and time:
/// it keeps no state, so tests can ask for the current at any instant.
/// </summary>
/// <param name="Kind">Shape of the movement.</param>
/// <param name="Strength">Highest speed the current adds, in units per second.</param>
/// <param name="PeriodSeconds">Duration of one beat or one breath (ignored by steady currents).</param>
public sealed record Current(CurrentKind Kind, float Strength, float PeriodSeconds = 1f)
{
    /// <summary>Still fluid.</summary>
    public static Current None { get; } = new(CurrentKind.None, 0f);

    /// <summary>Part of the period during which a heartbeat pushes.</summary>
    public const float PulseFraction = 0.25f;

    /// <summary>Velocity added to whatever floats at a position.</summary>
    /// <param name="position">Where, in world units.</param>
    /// <param name="mapCenter">Center of the map: heartbeats push away from it.</param>
    /// <param name="time">Seconds since the organ was invaded.</param>
    public Vector2 VelocityAt(Vector2 position, Vector2 mapCenter, float time)
    {
        var intensity = Intensity(time);
        switch (Kind)
        {
            case CurrentKind.Steady:
                return new Vector2(Strength, 0f);
            case CurrentKind.Pulse:
                var outward = position - mapCenter;
                return outward.LengthSquared() < 1f ? Vector2.Zero : Vector2.Normalize(outward) * (Strength * intensity);
            case CurrentKind.Breath:
                return new Vector2(0f, Strength * intensity);
            default:
                return Vector2.Zero;
        }
    }

    /// <summary>
    /// How strong the current is right now: 0 to 1 for heartbeats, -1 (exhaling) to 1 (inhaling)
    /// for breathing. The screen uses it too, so the picture always matches the push.
    /// </summary>
    /// <param name="time">Seconds since the organ was invaded.</param>
    public float Intensity(float time)
    {
        var phase = time / PeriodSeconds;
        phase -= MathF.Floor(phase);
        return Kind switch
        {
            CurrentKind.Steady => 1f,
            // The push comes at the end of the period, so an organ never starts with a shove.
            CurrentKind.Pulse => phase < 1f - PulseFraction ? 0f : MathF.Sin(MathF.PI * (phase - 1f + PulseFraction) / PulseFraction),
            CurrentKind.Breath => MathF.Sin(2f * MathF.PI * phase),
            _ => 0f,
        };
    }

    /// <summary>Number of heartbeats that have started pushing until now. It changes exactly once per beat.</summary>
    /// <param name="time">Seconds since the organ was invaded.</param>
    public int BeatCount(float time) =>
        Kind == CurrentKind.Pulse ? (int)MathF.Floor(time / PeriodSeconds + PulseFraction) : 0;
}

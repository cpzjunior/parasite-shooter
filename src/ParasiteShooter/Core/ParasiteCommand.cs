using System.Numerics;

namespace ParasiteShooter.Core;

/// <summary>
/// What a controller wants to do in this step. Controllers only state intentions; the
/// simulation enforces speed and rate of fire, so no device (and no autopilot) can cheat.
/// </summary>
/// <param name="Move">Direction and intensity of the movement; anything longer than 1 is cut to 1.</param>
/// <param name="Aim">Direction of the shots; zero keeps the current one.</param>
/// <param name="Fire">True to shoot.</param>
public readonly record struct ParasiteCommand(Vector2 Move, Vector2 Aim, bool Fire)
{
    /// <summary>Do nothing.</summary>
    public static ParasiteCommand Idle => default;
}

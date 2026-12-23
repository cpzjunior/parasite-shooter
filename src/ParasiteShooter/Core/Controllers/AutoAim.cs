using System.Numerics;
using ParasiteShooter.Core.Immunity;

namespace ParasiteShooter.Core.Controllers;

/// <summary>Finds a target automatically, for playing with one hand on the keyboard and for the autopilot.</summary>
public static class AutoAim
{
    /// <summary>Shots dissolve after this distance, so aiming farther is useless.</summary>
    public const float Range = World.ShotSpeed * World.ShotLifeSeconds;

    /// <summary>The nearest visible immune cell within range, or null.</summary>
    /// <param name="world">The run.</param>
    public static Enemy? FindTarget(IWorldView world)
    {
        Enemy? best = null;
        var bestDistance = Range;
        foreach (var enemy in world.Enemies)
        {
            // Measured from the edge of the body: a guardian is "near" long before its center is.
            var distance = Vector2.Distance(enemy.Position, world.Parasite.Position) - enemy.Radius;
            if (distance < bestDistance && world.Map.HasLineOfSight(world.Parasite.Position, enemy.Position))
            {
                bestDistance = distance;
                best = enemy;
            }
        }

        return best;
    }
}

using System;
using System.Numerics;

namespace ParasiteShooter.Core;

/// <summary>A shot, from the parasite or from an immune cell.</summary>
public sealed class Projectile
{
    /// <summary>Radius of every shot.</summary>
    public const float Radius = 6f;

    /// <summary>Creates a shot.</summary>
    /// <param name="position">Where it starts.</param>
    /// <param name="velocity">Direction and speed.</param>
    /// <param name="damage">Health taken by the hit.</param>
    /// <param name="fromParasite">Who fired it.</param>
    /// <param name="lifeSeconds">Time until it dissolves.</param>
    public Projectile(Vector2 position, Vector2 velocity, float damage, bool fromParasite, float lifeSeconds)
    {
        Position = position;
        Velocity = velocity;
        Damage = damage;
        FromParasite = fromParasite;
        LifeSeconds = lifeSeconds;
    }

    /// <summary>Center.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Direction and speed.</summary>
    public Vector2 Velocity { get; }

    /// <summary>Health taken by the hit.</summary>
    public float Damage { get; }

    /// <summary>True for the parasite's shots.</summary>
    public bool FromParasite { get; }

    /// <summary>Seconds until it dissolves; zero or less means it must be removed.</summary>
    public float LifeSeconds { get; internal set; }
}

/// <summary>A piece of biomass floating in the organ.</summary>
public sealed class Pickup
{
    /// <summary>Creates a piece of biomass.</summary>
    /// <param name="position">Where.</param>
    /// <param name="amount">How much it is worth.</param>
    public Pickup(Vector2 position, int amount)
    {
        Position = position;
        Amount = amount;
    }

    /// <summary>Center.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>How much it is worth.</summary>
    public int Amount { get; }

    /// <summary>Radius; bigger pieces are worth more.</summary>
    public float Radius => 6f + MathF.Min(8f, Amount);

    /// <summary>True once it was attracted: it then follows the parasite until collected.</summary>
    public bool IsAttracted { get; internal set; }

    /// <summary>True when it must be removed.</summary>
    public bool IsCollected { get; internal set; }
}

/// <summary>A cell of the organ that the parasite must infect.</summary>
public sealed class TargetCell
{
    /// <summary>Radius of the cell.</summary>
    public const float Radius = 34f;

    /// <summary>The parasite infects the cell while its center is closer than this.</summary>
    public const float InfectionRadius = 100f;

    /// <summary>Creates a healthy cell.</summary>
    /// <param name="position">Where.</param>
    public TargetCell(Vector2 position)
    {
        Position = position;
    }

    /// <summary>Center.</summary>
    public Vector2 Position { get; }

    /// <summary>From 0 (healthy) to 1 (infected). It never goes down: retreating is allowed.</summary>
    public float Progress { get; internal set; }

    /// <summary>True when fully infected.</summary>
    public bool IsInfected => Progress >= 1f;
}

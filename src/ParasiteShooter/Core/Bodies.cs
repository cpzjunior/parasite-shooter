using System;
using System.Numerics;

namespace ParasiteShooter.Core;

/// <summary>A shot, from the parasite or from an immune cell.</summary>
public sealed class Projectile
{
    /// <summary>Radius of a normal shot.</summary>
    public const float NormalRadius = 6f;

    /// <summary>Radius of a shot that breaks into others.</summary>
    public const float DustRadius = 12f;

    /// <summary>Creates a shot.</summary>
    /// <param name="position">Where it starts.</param>
    /// <param name="velocity">Direction and speed.</param>
    /// <param name="damage">Health taken by the hit.</param>
    /// <param name="fromParasite">Who fired it.</param>
    /// <param name="lifeSeconds">Time until it dissolves.</param>
    /// <param name="fragments">Shots it breaks into when it dissolves or hits a wall.</param>
    public Projectile(Vector2 position, Vector2 velocity, float damage, bool fromParasite, float lifeSeconds, int fragments = 0)
    {
        Fragments = fragments;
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

    /// <summary>Shots it breaks into at the end; zero after hitting somebody.</summary>
    public int Fragments { get; internal set; }

    /// <summary>Radius.</summary>
    public float Radius => Fragments > 0 ? DustRadius : NormalRadius;

    /// <summary>Seconds until it dissolves; zero or less means it must be removed.</summary>
    public float LifeSeconds { get; internal set; }
}

/// <summary>A sticky net on the floor. It takes a moment to form, so the player can leave.</summary>
public sealed class Web
{
    /// <summary>Radius of every net.</summary>
    public const float Radius = 66f;

    /// <summary>Seconds before it starts to hold.</summary>
    public const float FormingSeconds = 0.6f;

    /// <summary>Total duration, in seconds.</summary>
    public const float LifeSeconds = 5f;

    /// <summary>Creates a net that is still forming.</summary>
    /// <param name="position">Where.</param>
    public Web(Vector2 position)
    {
        Position = position;
    }

    /// <summary>Center.</summary>
    public Vector2 Position { get; }

    /// <summary>Seconds since it was dropped.</summary>
    public float Age { get; internal set; }

    /// <summary>True once it slows down whoever touches it.</summary>
    public bool IsActive => Age >= FormingSeconds;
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

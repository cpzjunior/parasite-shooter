using System;
using System.Numerics;

namespace ParasiteShooter.Core.Immunity;

/// <summary>An immune cell in the organ. It only holds state; <see cref="ImmuneSystem"/> decides what it does.</summary>
public sealed class Enemy
{
    /// <summary>
    /// Largest radius used against walls. White blood cells really do squeeze through gaps
    /// smaller than themselves; here it also keeps guardians from getting stuck in corridors.
    /// </summary>
    public const float MaxWallRadius = 28f;

    /// <summary>Creates a cell.</summary>
    /// <param name="spec">Its base numbers.</param>
    /// <param name="position">Where it appears.</param>
    /// <param name="healthMultiplier">Scale of the organ or wave.</param>
    /// <param name="damageMultiplier">Scale of the organ or wave.</param>
    /// <param name="guardian">Boss data, for guardians only.</param>
    public Enemy(EnemySpec spec, Vector2 position, float healthMultiplier = 1f, float damageMultiplier = 1f, GuardianSpec? guardian = null)
    {
        Spec = spec;
        Position = position;
        MaxHealth = spec.Health * healthMultiplier;
        Health = MaxHealth;
        Damage = spec.Damage * damageMultiplier;
        Guardian = guardian;
        AttackTimer = guardian?.AttackSeconds ?? 1f;
    }

    /// <summary>Base numbers.</summary>
    public EnemySpec Spec { get; }

    /// <summary>Boss data, or null for common cells.</summary>
    public GuardianSpec? Guardian { get; }

    /// <summary>Center of the body.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Direction it faces, for drawing.</summary>
    public Vector2 Facing { get; internal set; } = -Vector2.UnitX;

    /// <summary>Seconds since it appeared.</summary>
    public float Age { get; internal set; }

    /// <summary>Current health.</summary>
    public float Health { get; internal set; }

    /// <summary>Health when it appeared.</summary>
    public float MaxHealth { get; }

    /// <summary>Damage it deals, already scaled.</summary>
    public float Damage { get; }

    /// <summary>True when it must be removed.</summary>
    public bool IsDead { get; internal set; }

    /// <summary>Seconds left of the fuse of a mast cell, or null while it is not lit.</summary>
    public float? Fuse { get; internal set; }

    /// <summary>True while a guardian warns that it is about to dash.</summary>
    public bool IsWindingUp => WindUp > 0f;

    /// <summary>True while a guardian dashes.</summary>
    public bool IsCharging => ChargeTime > 0f;

    /// <summary>True while a guardian sucks the parasite closer.</summary>
    public bool IsPulling => PullTime > 0f;

    /// <summary>True while a guardian waits for the heart to beat.</summary>
    public bool IsWaitingForBeat => BeatRings > 0;

    /// <summary>Radius of the body.</summary>
    public float Radius => Spec.Radius;

    /// <summary>Radius used against walls.</summary>
    public float WallRadius => MathF.Min(Radius, MaxWallRadius);

    /// <summary>Speed received from hits; it fades quickly.</summary>
    internal Vector2 Knockback { get; set; }

    /// <summary>Seconds until the next shot or attack.</summary>
    internal float AttackTimer { get; set; }

    /// <summary>Position in the guardian's attack list.</summary>
    internal int AttackIndex { get; set; }

    /// <summary>Seconds left of the warning before a dash.</summary>
    internal float WindUp { get; set; }

    /// <summary>Seconds left of the dash.</summary>
    internal float ChargeTime { get; set; }

    /// <summary>Direction of the dash.</summary>
    public Vector2 ChargeDirection { get; internal set; }

    /// <summary>Seconds left of the suction.</summary>
    internal float PullTime { get; set; }

    /// <summary>Rings still to be released, one per heartbeat.</summary>
    internal int BeatRings { get; set; }

    /// <summary>Seconds until the next ring, in organs without a heartbeat.</summary>
    internal float BeatTimer { get; set; }

    /// <summary>Shots left in a spiral.</summary>
    internal int SpiralShots { get; set; }

    /// <summary>Seconds until the next shot of a spiral.</summary>
    internal float SpiralTimer { get; set; }

    /// <summary>Current angle of a spiral.</summary>
    internal float SpiralAngle { get; set; }
}

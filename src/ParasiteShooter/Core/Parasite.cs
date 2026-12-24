using System;
using System.Numerics;
using ParasiteShooter.Core.Evolution;
using ParasiteShooter.Core.Organs;

namespace ParasiteShooter.Core;

/// <summary>The player's character.</summary>
public sealed class Parasite
{
    /// <summary>Radius of the body.</summary>
    public const float Radius = 17f;

    /// <summary>Seconds without taking damage after being hurt, so a crowd cannot kill at once.</summary>
    public const float ProtectionSeconds = 0.55f;

    /// <summary>Part of the speed lost for each antibody attached.</summary>
    public const float SlowPerAntibody = 0.12f;

    /// <summary>Most speed antibodies can take away together.</summary>
    public const float MaxAntibodySlow = 0.48f;

    /// <summary>Seconds an antibody stays attached.</summary>
    public const float AntibodySeconds = 3.5f;

    /// <summary>Speed left inside a toxin cloud.</summary>
    public const float ToxinSpeed = 0.55f;

    /// <summary>Speed left inside a neutrophil's net.</summary>
    public const float WebSpeed = 0.5f;

    /// <summary>How fast the speed reaches its target: higher is snappier.</summary>
    private const float Responsiveness = 14f;

    private float _antibodyTimer;

    /// <summary>Creates a healthy parasite.</summary>
    /// <param name="position">Where it enters.</param>
    /// <param name="stats">Its abilities.</param>
    public Parasite(Vector2 position, ParasiteStats stats)
    {
        Position = position;
        Stats = stats;
        Health = stats.MaxHealth;
    }

    /// <summary>Center of the body.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Own speed, without the current.</summary>
    public Vector2 Velocity { get; private set; }

    /// <summary>Unit vector of the aim.</summary>
    public Vector2 Aim { get; private set; } = Vector2.UnitX;

    /// <summary>Current abilities.</summary>
    public ParasiteStats Stats { get; private set; }

    /// <summary>Current health.</summary>
    public float Health { get; private set; }

    /// <summary>Antibodies attached right now.</summary>
    public int Antibodies { get; private set; }

    /// <summary>Seconds of protection left after being hurt.</summary>
    public float Protection { get; private set; }

    /// <summary>True while inside a toxin cloud.</summary>
    public bool IsPoisoned { get; internal set; }

    /// <summary>True while caught in a net.</summary>
    public bool IsTangled { get; internal set; }

    /// <summary>True while touching acid.</summary>
    public bool IsBurning { get; internal set; }

    /// <summary>Seconds until the next shot is allowed.</summary>
    internal float FireTimer { get; set; }

    /// <summary>Top speed after antibodies, toxins and nets.</summary>
    public float CurrentSpeed =>
        Stats.Speed
        * (1f - MathF.Min(MaxAntibodySlow, Antibodies * SlowPerAntibody))
        * (IsPoisoned ? ToxinSpeed : 1f)
        * (IsTangled ? WebSpeed : 1f);

    /// <summary>Moves and turns according to a command, pushed by the current and stopped by walls.</summary>
    /// <param name="command">What the controller wants.</param>
    /// <param name="current">Velocity of the fluid.</param>
    /// <param name="map">The walls.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    internal void Move(ParasiteCommand command, Vector2 current, TissueMap map, float deltaSeconds)
    {
        var move = command.Move;
        if (move.LengthSquared() > 1f)
        {
            move = Vector2.Normalize(move);
        }

        // Exponential approach: the result does not depend on the size of the step.
        Velocity = Vector2.Lerp(move * CurrentSpeed, Velocity, MathF.Exp(-Responsiveness * deltaSeconds));
        Position = map.Resolve(Position + (Velocity + current) * deltaSeconds, Radius);

        if (command.Aim.LengthSquared() > 0.0001f)
        {
            Aim = Vector2.Normalize(command.Aim);
        }

        Protection = MathF.Max(0f, Protection - deltaSeconds);
        FireTimer = MathF.Max(0f, FireTimer - deltaSeconds);
        _antibodyTimer = MathF.Max(0f, _antibodyTimer - deltaSeconds);
        if (_antibodyTimer <= 0f)
        {
            Antibodies = 0;
        }
    }

    /// <summary>Takes a hit, unless still protected by the previous one.</summary>
    /// <param name="damage">Health to lose.</param>
    /// <returns>True if it hurt.</returns>
    internal bool TryHurt(float damage)
    {
        if (Protection > 0f)
        {
            return false;
        }

        Health = MathF.Max(0f, Health - damage);
        Protection = ProtectionSeconds;
        return true;
    }

    /// <summary>Continuous damage (acid): ignores the protection and does not start it.</summary>
    /// <param name="damage">Health to lose.</param>
    internal void Burn(float damage) => Health = MathF.Max(0f, Health - damage);

    /// <summary>Recovers health up to the maximum.</summary>
    /// <param name="amount">Health to recover.</param>
    internal void Heal(float amount) => Health = MathF.Min(Stats.MaxHealth, Health + amount);

    /// <summary>Sticks one more antibody and restarts the time they stay.</summary>
    internal void Attach()
    {
        Antibodies++;
        _antibodyTimer = AntibodySeconds;
    }

    /// <summary>Changes the abilities during a run; a bigger membrane also heals the difference.</summary>
    /// <param name="stats">New abilities.</param>
    internal void Evolve(ParasiteStats stats)
    {
        var growth = MathF.Max(0f, stats.MaxHealth - Stats.MaxHealth);
        Stats = stats;
        Heal(growth);
    }
}

using System;
using System.Collections.Generic;

namespace ParasiteShooter.Core.Evolution;

/// <summary>What the parasite can evolve.</summary>
public enum UpgradeKind
{
    /// <summary>More health.</summary>
    Membrane,

    /// <summary>Faster movement.</summary>
    Flagellum,

    /// <summary>Stronger shots.</summary>
    Venom,

    /// <summary>More shots per second and faster recovery of venom.</summary>
    Metabolism,

    /// <summary>More shots at once.</summary>
    Division,

    /// <summary>Attracts biomass from farther away.</summary>
    Chemotaxis,
}

/// <summary>The levels bought so far. Mutable, because it is saved as JSON with the campaign.</summary>
public sealed class Genome
{
    /// <summary>Highest level of every upgrade.</summary>
    public const int MaxLevel = 3;

    private static readonly int[] Costs = { 40, 90, 170 };

    /// <summary>Level of each upgrade; a missing entry means zero.</summary>
    public Dictionary<UpgradeKind, int> Levels { get; set; } = new();

    /// <summary>Current level of an upgrade.</summary>
    /// <param name="kind">Which upgrade.</param>
    public int LevelOf(UpgradeKind kind) => Levels.TryGetValue(kind, out var level) ? level : 0;

    /// <summary>True if the upgrade can still grow.</summary>
    /// <param name="kind">Which upgrade.</param>
    public bool CanEvolve(UpgradeKind kind) => LevelOf(kind) < MaxLevel;

    /// <summary>Biomass needed for the next level, or null at the top.</summary>
    /// <param name="kind">Which upgrade.</param>
    public int? NextCost(UpgradeKind kind) => CanEvolve(kind) ? Costs[LevelOf(kind)] : null;

    /// <summary>Raises an upgrade by one level.</summary>
    /// <param name="kind">Which upgrade.</param>
    /// <exception cref="InvalidOperationException">The upgrade is already at the top.</exception>
    public void Evolve(UpgradeKind kind)
    {
        if (!CanEvolve(kind))
        {
            throw new InvalidOperationException($"{kind} is already at level {MaxLevel}.");
        }

        Levels[kind] = LevelOf(kind) + 1;
    }

    /// <summary>Fixes values that may have been hand-edited in the save file.</summary>
    public void Sanitize()
    {
        Levels ??= new Dictionary<UpgradeKind, int>();
        foreach (var kind in new List<UpgradeKind>(Levels.Keys))
        {
            if (!Enum.IsDefined(kind))
            {
                Levels.Remove(kind);
                continue;
            }

            Levels[kind] = Math.Clamp(Levels[kind], 0, MaxLevel);
        }
    }
}

/// <summary>The parasite's abilities, computed from its genome.</summary>
/// <param name="MaxHealth">Health when full.</param>
/// <param name="Speed">Top speed, in units per second.</param>
/// <param name="Damage">Damage of each shot.</param>
/// <param name="FireSeconds">Time between shots.</param>
/// <param name="Projectiles">Shots fired at once.</param>
/// <param name="MagnetRadius">Distance from which biomass is attracted.</param>
/// <param name="RechargeSeconds">Time to refill the venom from empty.</param>
public sealed record ParasiteStats(
    float MaxHealth,
    float Speed,
    float Damage,
    float FireSeconds,
    int Projectiles,
    float MagnetRadius,
    float RechargeSeconds)
{
    /// <summary>A parasite without upgrades.</summary>
    public static ParasiteStats Base { get; } = new(100f, 230f, 1f, 0.27f, 1, 90f, 2f);

    /// <summary>
    /// Applies every level to <see cref="Base"/>. Stats are always recomputed from the genome,
    /// never changed in place, so a bonus can never be applied twice by accident.
    /// </summary>
    /// <param name="genome">Levels bought.</param>
    public static ParasiteStats From(Genome genome) => Base with
    {
        MaxHealth = Base.MaxHealth + 30f * genome.LevelOf(UpgradeKind.Membrane),
        Speed = Base.Speed * (1f + 0.1f * genome.LevelOf(UpgradeKind.Flagellum)),
        Damage = Base.Damage + 0.45f * genome.LevelOf(UpgradeKind.Venom),
        FireSeconds = Base.FireSeconds * MathF.Pow(0.86f, genome.LevelOf(UpgradeKind.Metabolism)),
        RechargeSeconds = Base.RechargeSeconds * MathF.Pow(0.86f, genome.LevelOf(UpgradeKind.Metabolism)),
        Projectiles = Base.Projectiles + genome.LevelOf(UpgradeKind.Division),
        MagnetRadius = Base.MagnetRadius + 60f * genome.LevelOf(UpgradeKind.Chemotaxis),
    };
}

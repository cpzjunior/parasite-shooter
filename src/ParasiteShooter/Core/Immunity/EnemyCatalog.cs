using System;
using System.Collections.Generic;

namespace ParasiteShooter.Core.Immunity;

/// <summary>The defenders of the body.</summary>
public enum EnemyKind
{
    /// <summary>The most common white blood cell: runs straight at the parasite.</summary>
    Neutrophil,

    /// <summary>A tiny protein that sticks to the parasite and slows it down.</summary>
    Antibody,

    /// <summary>Slow and tough "big eater".</summary>
    Macrophage,

    /// <summary>Keeps its distance and shoots.</summary>
    TCell,

    /// <summary>Bursts next to the parasite in a cloud of histamine.</summary>
    MastCell,

    /// <summary>The boss of an organ.</summary>
    Guardian,
}

/// <summary>How a cell acts. Several kinds may share a behavior with different numbers.</summary>
public enum EnemyBehavior
{
    /// <summary>Goes to the parasite and hurts by contact.</summary>
    Chase,

    /// <summary>Goes to the parasite and sticks to it.</summary>
    Attach,

    /// <summary>Stays at a distance and shoots.</summary>
    Shoot,

    /// <summary>Goes to the parasite and explodes.</summary>
    Burst,

    /// <summary>Chases and cycles through the attacks of its <see cref="GuardianSpec"/>.</summary>
    Guard,
}

/// <summary>Numbers of a kind of immune cell.</summary>
/// <param name="Kind">Which cell.</param>
/// <param name="Behavior">How it acts.</param>
/// <param name="Radius">Size of the body.</param>
/// <param name="Health">Damage it takes to destroy it.</param>
/// <param name="Speed">Top speed, in units per second.</param>
/// <param name="Damage">Damage of its contact, shot or explosion.</param>
/// <param name="Biomass">Biomass it leaves behind.</param>
public sealed record EnemySpec(
    EnemyKind Kind,
    EnemyBehavior Behavior,
    float Radius,
    float Health,
    float Speed,
    float Damage,
    int Biomass);

/// <summary>Base numbers of every immune cell; organs scale health and damage.</summary>
public static class EnemyCatalog
{
    private static readonly Dictionary<EnemyKind, EnemySpec> Specs = new()
    {
        [EnemyKind.Neutrophil] = new(EnemyKind.Neutrophil, EnemyBehavior.Chase, 17f, 3f, 125f, 12f, 1),
        [EnemyKind.Antibody] = new(EnemyKind.Antibody, EnemyBehavior.Attach, 11f, 1f, 170f, 3f, 1),
        [EnemyKind.Macrophage] = new(EnemyKind.Macrophage, EnemyBehavior.Chase, 32f, 14f, 64f, 24f, 4),
        [EnemyKind.TCell] = new(EnemyKind.TCell, EnemyBehavior.Shoot, 18f, 5f, 105f, 9f, 2),
        [EnemyKind.MastCell] = new(EnemyKind.MastCell, EnemyBehavior.Burst, 21f, 4f, 95f, 22f, 2),
    };

    /// <summary>Kinds that spawn normally (every one except the guardian).</summary>
    public static IReadOnlyCollection<EnemyKind> CommonKinds => Specs.Keys;

    /// <summary>Numbers of a common cell.</summary>
    /// <param name="kind">Which cell; guardians have their own <see cref="GuardianSpec"/>.</param>
    public static EnemySpec Get(EnemyKind kind) =>
        Specs.TryGetValue(kind, out var spec)
            ? spec
            : throw new ArgumentOutOfRangeException(nameof(kind), kind, "Guardians are described by GuardianSpec.");
}

/// <summary>Moves a guardian can use.</summary>
public enum GuardianAttack
{
    /// <summary>Stops, then dashes in a straight line.</summary>
    Charge,

    /// <summary>Shots in every direction at once.</summary>
    Ring,

    /// <summary>A stream of shots that turns around the body.</summary>
    Spiral,

    /// <summary>A few shots spread around the parasite's direction.</summary>
    Fan,

    /// <summary>Calls smaller cells.</summary>
    Summon,

    /// <summary>Drops sticky nets around the parasite. Real neutrophils do this too (NETs).</summary>
    Web,

    /// <summary>Waits for the next two heartbeats and releases a ring of shots on each.</summary>
    Beat,

    /// <summary>Slow dust balls that break into smaller shots.</summary>
    Dust,

    /// <summary>Throws a handful of antibodies.</summary>
    Volley,

    /// <summary>Sucks the parasite closer; swimming away resists it.</summary>
    Pull,
}

/// <summary>A guardian described as data: numbers plus the list of attacks it repeats in order.</summary>
/// <param name="Id">Identifier, also used in translation keys (<c>guardian.{Id}</c>).</param>
/// <param name="Health">Damage it takes to destroy it (not scaled by the organ).</param>
/// <param name="Speed">Walking speed.</param>
/// <param name="AttackSeconds">Pause between attacks; shorter below half health.</param>
/// <param name="Attacks">Attacks, repeated in this order so players can learn the pattern.</param>
/// <param name="Radius">Size of the body.</param>
/// <param name="AttacksInPairs">True to use two attacks at once below half health.</param>
public sealed record GuardianSpec(
    string Id,
    float Health,
    float Speed,
    float AttackSeconds,
    IReadOnlyList<GuardianAttack> Attacks,
    float Radius,
    bool AttacksInPairs = false)
{
    /// <summary>Contact damage before the organ's multiplier.</summary>
    public const float ContactDamage = 22f;

    /// <summary>Biomass left behind.</summary>
    public const int Biomass = 40;

    /// <summary>Turns the guardian into a normal cell spec, so the simulation handles both the same way.</summary>
    public EnemySpec ToEnemySpec() =>
        new(EnemyKind.Guardian, EnemyBehavior.Guard, Radius, Health, Speed, ContactDamage, Biomass);
}

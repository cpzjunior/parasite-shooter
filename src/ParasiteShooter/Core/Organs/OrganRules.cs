using System;
using System.Collections.Generic;
using ParasiteShooter.Core.Immunity;

namespace ParasiteShooter.Core.Organs;

/// <summary>General shape of the generated map.</summary>
public enum MapStyle
{
    /// <summary>Irregular caves.</summary>
    Cave,

    /// <summary>Four rooms connected by valves, like the heart.</summary>
    Chambers,

    /// <summary>One long corridor folded over itself, like the intestines.</summary>
    Folds,
}

/// <summary>Places that affect the parasite while it is inside them.</summary>
public enum ZoneKind
{
    /// <summary>Hurts continuously.</summary>
    Acid,

    /// <summary>Slows down.</summary>
    Toxin,
}

/// <summary>How often an immune cell shows up, relative to the others in the same organ.</summary>
/// <param name="Kind">Type of cell.</param>
/// <param name="Weight">Relative chance.</param>
public sealed record SpawnWeight(EnemyKind Kind, int Weight);

/// <summary>
/// Everything that makes an organ different, as data. The simulation has no
/// <c>if (organ == Heart)</c>: a new organ is a new entry in <see cref="OrganCatalog"/>.
/// </summary>
/// <param name="Id">Which organ.</param>
/// <param name="Style">Shape of the map.</param>
/// <param name="WallDensity">For caves: chance of a tile starting as tissue before smoothing.</param>
/// <param name="Current">Movement of the fluid.</param>
/// <param name="TargetCells">Cells to infect before the guardian appears.</param>
/// <param name="InfectionSeconds">Time next to a cell needed to infect it.</param>
/// <param name="Zone">Kind of special zone, or null for none.</param>
/// <param name="ZoneCount">Number of special zones.</param>
/// <param name="BiomassSpots">Biomass clusters lying around the map.</param>
/// <param name="SpawnSeconds">Average time between two immune cells at the start.</param>
/// <param name="MaxAlive">Most immune cells alive at the same time.</param>
/// <param name="EnemyHealth">Multiplier on the health of immune cells.</param>
/// <param name="EnemyDamage">Multiplier on the damage of immune cells.</param>
/// <param name="Spawns">Which immune cells defend the organ.</param>
/// <param name="Guardian">The boss.</param>
public sealed record OrganRules(
    OrganId Id,
    MapStyle Style,
    float WallDensity,
    Current Current,
    int TargetCells,
    float InfectionSeconds,
    ZoneKind? Zone,
    int ZoneCount,
    int BiomassSpots,
    float SpawnSeconds,
    int MaxAlive,
    float EnemyHealth,
    float EnemyDamage,
    IReadOnlyList<SpawnWeight> Spawns,
    GuardianSpec Guardian);

/// <summary>The six organs of the campaign. The numbers were tuned by simulation (see docs/04-campaign).</summary>
public static class OrganCatalog
{
    /// <summary>Every organ, in campaign order.</summary>
    public static IReadOnlyList<OrganRules> All { get; } = new[]
    {
        new OrganRules(
            OrganId.Bloodstream, MapStyle.Cave, 0.36f,
            new Current(CurrentKind.Steady, 22f),
            TargetCells: 3, InfectionSeconds: 2f, Zone: null, ZoneCount: 0, BiomassSpots: 14,
            SpawnSeconds: 3f, MaxAlive: 6, EnemyHealth: 0.6f, EnemyDamage: 0.38f,
            new[] { new SpawnWeight(EnemyKind.Neutrophil, 4), new SpawnWeight(EnemyKind.Antibody, 1) },
            new GuardianSpec("GiantNeutrophil", 23f, 66f, 3.8f, new[] { GuardianAttack.Web, GuardianAttack.Charge }, Radius: 46f)),
        new OrganRules(
            OrganId.Heart, MapStyle.Chambers, 0f,
            new Current(CurrentKind.Pulse, 260f, 1.8f),
            TargetCells: 4, InfectionSeconds: 2.2f, Zone: null, ZoneCount: 0, BiomassSpots: 14,
            SpawnSeconds: 2.1f, MaxAlive: 11, EnemyHealth: 0.72f, EnemyDamage: 0.5f,
            new[] { new SpawnWeight(EnemyKind.Neutrophil, 5), new SpawnWeight(EnemyKind.Antibody, 3), new SpawnWeight(EnemyKind.Macrophage, 1) },
            new GuardianSpec("CardiacMacrophage", 45f, 60f, 3f, new[] { GuardianAttack.Beat, GuardianAttack.Charge }, Radius: 50f)),
        new OrganRules(
            OrganId.Lungs, MapStyle.Cave, 0.4f,
            new Current(CurrentKind.Breath, 85f, 7f),
            TargetCells: 4, InfectionSeconds: 2.4f, Zone: null, ZoneCount: 0, BiomassSpots: 15,
            SpawnSeconds: 1.9f, MaxAlive: 13, EnemyHealth: 0.95f, EnemyDamage: 0.8f,
            new[] { new SpawnWeight(EnemyKind.Neutrophil, 4), new SpawnWeight(EnemyKind.Antibody, 3), new SpawnWeight(EnemyKind.Macrophage, 1), new SpawnWeight(EnemyKind.TCell, 2) },
            new GuardianSpec("DustCell", 98f, 70f, 2.5f, new[] { GuardianAttack.Dust, GuardianAttack.Fan, GuardianAttack.Summon }, Radius: 56f)),
        new OrganRules(
            OrganId.Intestines, MapStyle.Folds, 0f,
            Current.None,
            TargetCells: 5, InfectionSeconds: 2.4f, Zone: ZoneKind.Acid, ZoneCount: 10, BiomassSpots: 16,
            SpawnSeconds: 1.8f, MaxAlive: 14, EnemyHealth: 1.25f, EnemyDamage: 1.15f,
            new[] { new SpawnWeight(EnemyKind.Neutrophil, 4), new SpawnWeight(EnemyKind.Antibody, 3), new SpawnWeight(EnemyKind.TCell, 2), new SpawnWeight(EnemyKind.MastCell, 3) },
            new GuardianSpec("PeyerSentinel", 145f, 68f, 2.3f, new[] { GuardianAttack.Volley, GuardianAttack.Ring, GuardianAttack.Summon, GuardianAttack.Fan }, Radius: 62f)),
        new OrganRules(
            OrganId.Liver, MapStyle.Cave, 0.42f,
            Current.None,
            TargetCells: 5, InfectionSeconds: 2.6f, Zone: ZoneKind.Toxin, ZoneCount: 12, BiomassSpots: 17,
            SpawnSeconds: 1.7f, MaxAlive: 16, EnemyHealth: 1.4f, EnemyDamage: 1.1f,
            new[] { new SpawnWeight(EnemyKind.Neutrophil, 4), new SpawnWeight(EnemyKind.Antibody, 3), new SpawnWeight(EnemyKind.Macrophage, 2), new SpawnWeight(EnemyKind.TCell, 2), new SpawnWeight(EnemyKind.MastCell, 2) },
            new GuardianSpec("KupfferCell", 205f, 72f, 2.4f, new[] { GuardianAttack.Pull, GuardianAttack.Ring, GuardianAttack.Charge, GuardianAttack.Spiral }, Radius: 54f)),
        new OrganRules(
            OrganId.Brain, MapStyle.Cave, 0.38f,
            new Current(CurrentKind.Pulse, 150f, 3.2f),
            TargetCells: 6, InfectionSeconds: 2.6f, Zone: ZoneKind.Toxin, ZoneCount: 6, BiomassSpots: 18,
            SpawnSeconds: 1.5f, MaxAlive: 18, EnemyHealth: 1.75f, EnemyDamage: 1.3f,
            new[] { new SpawnWeight(EnemyKind.Neutrophil, 4), new SpawnWeight(EnemyKind.Antibody, 3), new SpawnWeight(EnemyKind.Macrophage, 2), new SpawnWeight(EnemyKind.TCell, 3), new SpawnWeight(EnemyKind.MastCell, 2) },
            new GuardianSpec("MicrogliaPrime", 265f, 80f, 2f, new[] { GuardianAttack.Ring, GuardianAttack.Summon, GuardianAttack.Spiral, GuardianAttack.Charge, GuardianAttack.Fan }, Radius: 58f, AttacksInPairs: true)),
    };

    /// <summary>Rules of an organ.</summary>
    /// <param name="id">Which organ.</param>
    public static OrganRules Get(OrganId id) => All[(int)id];

    /// <summary>
    /// Rules of an organ for survival: same map, current and zones, but every organ defends
    /// itself with the same strength. There, the waves are what makes the run harder.
    /// </summary>
    /// <param name="id">Which organ.</param>
    public static OrganRules ForSurvival(OrganId id) => Get(id) with { EnemyHealth = 0.65f, EnemyDamage = 0.6f };

    /// <summary>The organ that comes after another one, or null after the last.</summary>
    /// <param name="id">Current organ.</param>
    public static OrganId? Next(OrganId id) => (int)id + 1 < All.Count ? (OrganId)((int)id + 1) : null;

    /// <summary>Seed of an organ's map: the same campaign always shows the same organ, even after a defeat.</summary>
    /// <param name="campaignSeed">Seed saved with the campaign.</param>
    /// <param name="id">Which organ.</param>
    public static int MapSeed(int campaignSeed, OrganId id) => unchecked(campaignSeed + (int)id * 7919);
}

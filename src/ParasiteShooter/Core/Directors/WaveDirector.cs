using System;
using System.Collections.Generic;
using System.Linq;
using ParasiteShooter.Core.Events;
using ParasiteShooter.Core.Evolution;
using ParasiteShooter.Core.Immunity;
using ParasiteShooter.Core.Organs;

namespace ParasiteShooter.Core.Directors;

/// <summary>
/// Survival mode: endless waves that grow. After each wave the run stops and the player
/// chooses one of three upgrades; every fifth wave brings a guardian.
/// </summary>
public sealed class WaveDirector : IDirector
{
    /// <summary>A guardian comes every this many waves.</summary>
    public const int GuardianEvery = 5;

    /// <summary>Upgrades offered after each wave.</summary>
    public const int OfferCount = 3;

    /// <summary>Health recovered after each wave.</summary>
    public const float WaveHeal = 25f;

    private const float SpawnSeconds = 0.7f;
    private const float BreakSeconds = 2f;
    private const int MaxAlive = 26;

    // The wave in which each kind joins: new threats come one at a time.
    private static readonly (EnemyKind Kind, int FirstWave)[] Arrivals =
    {
        (EnemyKind.Neutrophil, 1),
        (EnemyKind.Antibody, 2),
        (EnemyKind.TCell, 3),
        (EnemyKind.Macrophage, 4),
        (EnemyKind.MastCell, 6),
    };

    private readonly IEventBus _events;
    private readonly List<UpgradeKind> _offers = new();
    private float _timer = BreakSeconds;
    private int _toSpawn;
    private bool _isFighting;
    private World? _world;

    /// <summary>Creates the director.</summary>
    /// <param name="events">Where waves are announced.</param>
    public WaveDirector(IEventBus events)
    {
        _events = events;
    }

    /// <inheritdoc />
    public bool UsesTargets => false;

    /// <inheritdoc />
    public bool IsWaiting => _offers.Count > 0;

    /// <summary>Current wave, from 1 (0 before the first).</summary>
    public int Wave { get; private set; }

    /// <summary>Waves completely cleared: the score of the mode.</summary>
    public int WavesCleared { get; private set; }

    /// <summary>Upgrades to choose from; empty while fighting.</summary>
    public IReadOnlyList<UpgradeKind> Offers => _offers;

    /// <summary>Immune cells of a wave, guardian not included.</summary>
    /// <param name="wave">Wave number, from 1.</param>
    public static int SizeOf(int wave) => Math.Min(60, 4 + wave * 2);

    /// <summary>Health multiplier of a wave.</summary>
    /// <param name="wave">Wave number, from 1.</param>
    public static float HealthOf(int wave) => 1f + 0.15f * (wave - 1);

    /// <summary>
    /// Damage multiplier of a wave. It never stops growing, while the parasite's upgrades do:
    /// that is what guarantees that every run ends.
    /// </summary>
    /// <param name="wave">Wave number, from 1.</param>
    public static float DamageOf(int wave) => 1f + 0.08f * (wave - 1);

    /// <summary>Takes one of the offered upgrades and lets the run continue.</summary>
    /// <param name="kind">One of <see cref="Offers"/>.</param>
    public void Choose(UpgradeKind kind)
    {
        if (!_offers.Contains(kind))
        {
            throw new ArgumentException($"{kind} was not offered.", nameof(kind));
        }

        _world!.Evolve(kind);
        _offers.Clear();
    }

    /// <inheritdoc />
    public void Update(World world, float deltaSeconds)
    {
        _world = world;
        _timer -= deltaSeconds;
        if (!_isFighting)
        {
            if (_timer <= 0f)
            {
                StartWave(world);
            }

            return;
        }

        if (_toSpawn > 0)
        {
            if (_timer <= 0f && world.Enemies.Count < MaxAlive)
            {
                _timer = SpawnSeconds;
                _toSpawn--;
                var kinds = Arrivals.Where(arrival => arrival.FirstWave <= Wave).ToArray();
                world.Spawn(kinds[world.Random.Next(kinds.Length)].Kind, HealthOf(Wave), DamageOf(Wave));
            }
        }
        else if (world.Enemies.Count == 0)
        {
            FinishWave(world);
        }
    }

    /// <summary>Starts the next wave, with a guardian when it is time.</summary>
    private void StartWave(World world)
    {
        _isFighting = true;
        _timer = 0f;
        Wave++;
        _toSpawn = SizeOf(Wave);
        _events.Publish(new WaveStarted(Wave));

        if (Wave % GuardianEvery == 0)
        {
            var guardians = OrganCatalog.All;
            var guardian = guardians[(Wave / GuardianEvery - 1) % guardians.Count].Guardian;
            world.SpawnGuardian(guardian, 1f + 0.04f * Wave, DamageOf(Wave));
        }
    }

    /// <summary>Rewards the player and offers upgrades that can still grow.</summary>
    private void FinishWave(World world)
    {
        _isFighting = false;
        _timer = BreakSeconds;
        WavesCleared = Wave;
        world.Parasite.Heal(WaveHeal);

        var options = Enum.GetValues<UpgradeKind>().Where(world.Genome.CanEvolve).ToArray();
        world.Random.Shuffle(options);
        _offers.AddRange(options.Take(OfferCount));
        _events.Publish(new WaveCleared(Wave));
    }
}

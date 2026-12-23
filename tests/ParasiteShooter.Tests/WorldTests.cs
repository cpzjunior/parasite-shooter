using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ParasiteShooter.Core;
using ParasiteShooter.Core.Directors;
using ParasiteShooter.Core.Events;
using ParasiteShooter.Core.Evolution;
using ParasiteShooter.Core.Immunity;
using ParasiteShooter.Core.Organs;
using Xunit;

namespace ParasiteShooter.Tests;

/// <summary>Small, empty situations: one room, no current and nothing that the test did not put there.</summary>
public class WorldTests
{
    private const float Step = 1f / 60f;
    private static readonly Vector2 Middle = new(640f, 640f);
    private readonly EventBus _events = new();
    private readonly Genome _genome = new();

    /// <summary>A director that never does anything.</summary>
    private sealed class QuietDirector : IDirector
    {
        public bool UsesTargets => true;

        public bool IsWaiting => false;

        public void Update(World world, float deltaSeconds)
        {
        }
    }

    private World CreateWorld(IDirector? director = null, Zone? zone = null, Vector2? target = null, Current? current = null)
    {
        var solid = new bool[20, 20];
        for (var i = 0; i < 20; i++)
        {
            solid[i, 0] = solid[i, 19] = solid[0, i] = solid[19, i] = true;
        }

        var layout = new OrganLayout(
            new TissueMap(solid),
            Middle,
            target is { } position ? new[] { position } : Array.Empty<Vector2>(),
            zone is null ? Array.Empty<Zone>() : new[] { zone },
            Array.Empty<Vector2>());
        var rules = OrganCatalog.Get(OrganId.Bloodstream) with { Current = current ?? Current.None, EnemyHealth = 1f, EnemyDamage = 1f };
        return new World(rules, layout, _genome, director ?? new QuietDirector(), _events, 1);
    }

    private static void Run(World world, float seconds, ParasiteCommand command = default)
    {
        for (var i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            world.Update(Step, command);
        }
    }

    [Fact]
    public void Diagonal_movement_is_not_faster()
    {
        var straight = CreateWorld();
        var diagonal = CreateWorld();

        Run(straight, 1f, new ParasiteCommand(new Vector2(1f, 0f), Vector2.Zero, false));
        Run(diagonal, 1f, new ParasiteCommand(new Vector2(1f, 1f), Vector2.Zero, false));

        Assert.Equal(
            Vector2.Distance(Middle, straight.Parasite.Position),
            Vector2.Distance(Middle, diagonal.Parasite.Position),
            1);
    }

    [Fact]
    public void Movement_does_not_depend_much_on_the_step_size()
    {
        var fine = CreateWorld();
        var coarse = CreateWorld();
        var command = new ParasiteCommand(Vector2.UnitX, Vector2.Zero, false);

        for (var i = 0; i < 120; i++)
        {
            fine.Update(1f / 120f, command);
        }

        for (var i = 0; i < 30; i++)
        {
            coarse.Update(1f / 30f, command);
        }

        Assert.InRange(Vector2.Distance(fine.Parasite.Position, coarse.Parasite.Position), 0f, 5f);
    }

    [Fact]
    public void Shots_destroy_a_cell_and_leave_its_biomass()
    {
        var world = CreateWorld();
        world.SpawnAt(EnemyKind.Neutrophil, Middle + new Vector2(300f, 0f));
        var destroyed = 0;
        _events.Subscribe<EnemyDestroyed>(_ => destroyed++);

        Run(world, 1.6f, new ParasiteCommand(Vector2.Zero, Vector2.UnitX, true));

        Assert.Equal(1, destroyed);
        Assert.Equal(1, world.Destroyed);
        Assert.Empty(world.Enemies);
        Assert.Equal(1, world.Biomass + world.Pickups.Sum(pickup => pickup.Amount));
    }

    [Fact]
    public void Rate_of_fire_is_limited_by_the_simulation()
    {
        var world = CreateWorld();
        var shots = 0;
        _events.Subscribe<ParasiteFired>(_ => shots++);

        Run(world, 2.7f, new ParasiteCommand(Vector2.Zero, Vector2.UnitX, true));

        // 2.7 s / 0.27 s = 10 volleys at most, plus the first one.
        Assert.InRange(shots, 9, 11);
    }

    [Fact]
    public void Division_fires_a_symmetric_fan()
    {
        _genome.Evolve(UpgradeKind.Division);
        _genome.Evolve(UpgradeKind.Division);
        var world = CreateWorld();

        world.Update(Step, new ParasiteCommand(Vector2.Zero, Vector2.UnitX, true));

        Assert.Equal(3, world.Projectiles.Count);
        Assert.Equal(0f, world.Projectiles.Sum(projectile => projectile.Velocity.Y), 1);
    }

    [Fact]
    public void Contact_hurts_once_per_protection_time()
    {
        var world = CreateWorld();
        world.SpawnAt(EnemyKind.Macrophage, Middle + new Vector2(20f, 0f));

        Run(world, Parasite.ProtectionSeconds - 0.1f);

        Assert.Equal(76f, world.Parasite.Health, 1);
    }

    [Fact]
    public void Antibodies_stick_slow_down_and_fall_off()
    {
        var world = CreateWorld();
        world.SpawnAt(EnemyKind.Antibody, Middle + new Vector2(10f, 0f));
        world.SpawnAt(EnemyKind.Antibody, Middle - new Vector2(10f, 0f));

        Run(world, 0.2f);
        Assert.Equal(2, world.Parasite.Antibodies);
        Assert.Equal(230f * 0.76f, world.Parasite.CurrentSpeed, 1);

        Run(world, Parasite.AntibodySeconds);
        Assert.Equal(0, world.Parasite.Antibodies);
        Assert.Equal(230f, world.Parasite.CurrentSpeed, 1);
    }

    [Fact]
    public void Mast_cell_warns_before_exploding_and_hurts_its_own_side()
    {
        var world = CreateWorld();
        world.SpawnAt(EnemyKind.MastCell, Middle + new Vector2(60f, 0f));
        world.SpawnAt(EnemyKind.TCell, Middle + new Vector2(90f, 0f));
        var exploded = 0;
        _events.Subscribe<Exploded>(_ => exploded++);

        Run(world, 0.5f);
        Assert.Equal(0, exploded);
        Assert.Equal(100f, world.Parasite.Health);

        Run(world, 0.4f);
        Assert.Equal(1, exploded);
        Assert.True(world.Parasite.Health < 100f);
        Assert.DoesNotContain(world.Enemies, enemy => enemy.Spec.Kind == EnemyKind.TCell);
    }

    [Fact]
    public void Shooter_keeps_its_distance_and_shoots()
    {
        var world = CreateWorld();
        world.SpawnAt(EnemyKind.TCell, Middle + new Vector2(150f, 0f));
        var fired = 0;
        _events.Subscribe<EnemyFired>(_ => fired++);

        Run(world, 3f);

        Assert.InRange(fired, 1, 2);
        Assert.True(Vector2.Distance(world.Enemies[0].Position, Middle) > 230f);
    }

    [Fact]
    public void Acid_burns_and_toxin_slows()
    {
        var acid = CreateWorld(zone: new Zone(ZoneKind.Acid, Middle, 100f));
        var toxin = CreateWorld(zone: new Zone(ZoneKind.Toxin, Middle, 100f));

        Run(acid, 1f);
        Run(toxin, 1f);

        Assert.Equal(100f - World.AcidDamagePerSecond, acid.Parasite.Health, 1);
        Assert.Equal(100f, toxin.Parasite.Health);
        Assert.Equal(230f * Parasite.ToxinSpeed, toxin.Parasite.CurrentSpeed, 1);
    }

    [Fact]
    public void Current_carries_the_parasite()
    {
        var world = CreateWorld(current: new Current(CurrentKind.Steady, 50f));

        Run(world, 1f);

        Assert.Equal(50f, world.Parasite.Position.X - Middle.X, 0);
    }

    [Fact]
    public void Infection_progress_survives_a_retreat()
    {
        var world = CreateWorld(target: Middle + new Vector2(80f, 0f));
        Run(world, 1f);
        var progress = world.Targets[0].Progress;

        Run(world, 1.5f, new ParasiteCommand(-Vector2.UnitX, Vector2.Zero, false));

        Assert.InRange(progress, 0.4f, 0.6f);
        Assert.True(world.Targets[0].Progress >= progress);
        Assert.False(world.Targets[0].IsInfected);
    }

    [Fact]
    public void Campaign_is_won_by_infecting_and_defeating_the_guardian()
    {
        var world = CreateWorld(new InfectionDirector(), target: Middle);
        var guardians = new List<string>();
        RunEnded? ended = null;
        _events.Subscribe<GuardianAppeared>(e => guardians.Add(e.Guardian.Id));
        _events.Subscribe<RunEnded>(e => ended = e);

        Run(world, 2.2f);
        Assert.Equal(new[] { "GiantNeutrophil" }, guardians);
        Assert.Equal(RunPhase.Playing, world.Phase);

        world.HurtEnemy(world.Guardian!, 10_000f);
        Run(world, 0.1f);

        Assert.Equal(RunPhase.Won, world.Phase);
        Assert.True(ended!.Value.Won);

        // The guardian's biomass counts even if nobody had time to collect it.
        Assert.True(ended.Value.Biomass >= GuardianSpec.Biomass);
    }

    [Fact]
    public void Run_is_lost_without_health_and_ends_only_once()
    {
        var world = CreateWorld();
        var ends = 0;
        _events.Subscribe<RunEnded>(_ => ends++);

        world.HurtParasite(1_000f);
        Run(world, 0.1f);
        world.Finish(won: true);

        Assert.Equal(RunPhase.Lost, world.Phase);
        Assert.Equal(1, ends);
    }

    [Fact]
    public void Survival_waits_for_the_choice_and_applies_it()
    {
        var director = new WaveDirector(_events);
        var world = CreateWorld(director);

        for (var i = 0; i < 60 * 60 && !director.IsWaiting; i++)
        {
            foreach (var enemy in world.Enemies.ToArray())
            {
                world.HurtEnemy(enemy, 10_000f);
            }

            world.Update(Step, ParasiteCommand.Idle);
        }

        Assert.Equal(1, director.WavesCleared);
        Assert.Equal(WaveDirector.OfferCount, director.Offers.Distinct().Count());

        var time = world.Time;
        world.Update(Step, ParasiteCommand.Idle);
        Assert.Equal(time, world.Time);

        var choice = director.Offers[0];
        director.Choose(choice);
        world.Update(Step, ParasiteCommand.Idle);

        Assert.Equal(1, world.Genome.LevelOf(choice));
        Assert.True(world.Time > time);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ParasiteShooter.Core;
using ParasiteShooter.Core.Controllers;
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
    public void Holding_the_trigger_runs_dry_and_blocks_until_the_venom_recovers()
    {
        var world = CreateWorld();
        var shots = 0;
        var dry = 0;
        _events.Subscribe<ParasiteFired>(_ => shots++);
        _events.Subscribe<VenomSpent>(_ => dry++);
        var hold = new ParasiteCommand(Vector2.Zero, Vector2.UnitX, true);

        Run(world, 5.7f, hold);
        Assert.Equal(20, shots);
        Assert.Equal(1, dry);
        Assert.True(world.Parasite.IsDry);

        // Delay (0.4 s) plus 30% of the recharge (0.6 s): then it shoots again by itself.
        Run(world, 1.2f, hold);
        Assert.InRange(shots, 21, 24);
        Assert.False(world.Parasite.IsDry);
    }

    [Fact]
    public void Venom_refills_after_a_short_pause()
    {
        var world = CreateWorld();
        Run(world, 1f, new ParasiteCommand(Vector2.Zero, Vector2.UnitX, true));
        var left = world.Parasite.Venom;

        Run(world, 0.1f);
        Assert.Equal(left, world.Parasite.Venom);

        Run(world, 2.4f);
        Assert.Equal(1f, world.Parasite.Venom);
    }

    [Fact]
    public void Automatic_trigger_never_runs_dry()
    {
        var world = CreateWorld();
        var trigger = new TriggerRhythm();
        var dry = 0;
        _events.Subscribe<VenomSpent>(_ => dry++);

        for (var i = 0; i < 60 * 20; i++)
        {
            world.Update(Step, new ParasiteCommand(Vector2.Zero, Vector2.UnitX, trigger.ShouldFire(world.Parasite)));
        }

        Assert.Equal(0, dry);
        Assert.InRange(world.Parasite.Venom, 0.01f, 1f);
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

    /// <summary>A world with a guardian that uses only one attack, once.</summary>
    private World FaceGuardian(GuardianAttack attack, Current? current = null, bool inPairs = false, params GuardianAttack[] others)
    {
        var world = CreateWorld(current: current);
        world.SpawnGuardian(new GuardianSpec("Test", 100f, 0f, 1f, others.Prepend(attack).ToArray(), 50f, inPairs));
        world.Guardian!.Position = Middle + new Vector2(300f, 0f);
        return world;
    }

    [Fact]
    public void Nets_warn_then_slow_down_then_disappear()
    {
        var world = FaceGuardian(GuardianAttack.Web);

        Run(world, 1.3f);
        Assert.Equal(3, world.Webs.Count);
        Assert.False(world.Parasite.IsTangled);

        Run(world, 0.6f);
        Assert.True(world.Parasite.IsTangled);
        Assert.Equal(230f * Parasite.WebSpeed, world.Parasite.CurrentSpeed, 1);

        // The guardian repeats the attack, so only the age of the first nets can be checked.
        Run(world, 6f);
        Assert.All(world.Webs, web => Assert.True(web.Age < Web.LifeSeconds));
    }

    [Fact]
    public void Heart_guardian_shoots_exactly_on_the_beat()
    {
        var world = FaceGuardian(GuardianAttack.Beat, new Current(CurrentKind.Pulse, 0f, 2f));
        var beats = new List<float>();
        var rings = new List<float>();
        _events.Subscribe<HeartBeat>(_ => beats.Add(world.Time));
        _events.Subscribe<EnemyFired>(_ => rings.Add(world.Time));

        Run(world, 4f);

        Assert.Equal(2, beats.Count);
        Assert.Equal(beats, rings);
    }

    [Fact]
    public void Heart_guardian_also_works_without_a_heartbeat()
    {
        var world = FaceGuardian(GuardianAttack.Beat);
        var rings = 0;
        _events.Subscribe<EnemyFired>(_ => rings++);

        Run(world, 1.1f);
        world.Guardian!.AttackTimer = 99f;
        Run(world, 3f);

        Assert.Equal(2, rings);
    }

    [Fact]
    public void Dust_breaks_into_smaller_shots()
    {
        var world = FaceGuardian(GuardianAttack.Dust);
        world.Guardian!.AttackTimer = 0f;

        world.Update(Step, ParasiteCommand.Idle);
        Assert.Equal(3, world.Projectiles.Count);
        Assert.All(world.Projectiles, dust => Assert.Equal(Projectile.DustRadius, dust.Radius));

        world.Guardian.AttackTimer = 99f;
        Run(world, 1.2f);
        Assert.InRange(world.Projectiles.Count, 14, 21);
        Assert.All(world.Projectiles, fragment => Assert.Equal(Projectile.NormalRadius, fragment.Radius));
    }

    [Fact]
    public void Volley_throws_antibodies()
    {
        var world = FaceGuardian(GuardianAttack.Volley);

        Run(world, 1.1f);

        Assert.Equal(4, world.Enemies.Count(enemy => enemy.Spec.Kind == EnemyKind.Antibody));
    }

    [Fact]
    public void Suction_moves_the_parasite_but_can_be_resisted()
    {
        var still = FaceGuardian(GuardianAttack.Pull);
        var swimming = FaceGuardian(GuardianAttack.Pull);
        still.Guardian!.AttackTimer = swimming.Guardian!.AttackTimer = 0f;

        Run(still, 1f);
        Run(swimming, 1f, new ParasiteCommand(-Vector2.UnitX, Vector2.Zero, false));

        Assert.True(still.Parasite.Position.X > Middle.X + 100f);
        Assert.True(swimming.Parasite.Position.X < Middle.X);
    }

    [Fact]
    public void Last_guardian_attacks_in_pairs_only_when_weak()
    {
        var strong = FaceGuardian(GuardianAttack.Web, null, true, GuardianAttack.Fan);
        var weak = FaceGuardian(GuardianAttack.Web, null, true, GuardianAttack.Fan);
        weak.HurtEnemy(weak.Guardian!, 60f);
        strong.Guardian!.AttackTimer = weak.Guardian!.AttackTimer = 0f;

        strong.Update(Step, ParasiteCommand.Idle);
        weak.Update(Step, ParasiteCommand.Idle);

        Assert.Equal(3, strong.Webs.Count);
        Assert.Empty(strong.Projectiles);
        Assert.Equal(3, weak.Webs.Count);
        Assert.Equal(5, weak.Projectiles.Count);
    }

    [Fact]
    public void Every_guardian_has_its_own_size_and_a_different_opening()
    {
        var guardians = OrganCatalog.All.Select(rules => rules.Guardian).ToArray();

        Assert.Equal(guardians.Length, guardians.Select(guardian => guardian.Radius).Distinct().Count());
        Assert.Equal(guardians.Length, guardians.Select(guardian => guardian.Attacks[0]).Distinct().Count());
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

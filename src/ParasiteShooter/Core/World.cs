using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ParasiteShooter.Core.Directors;
using ParasiteShooter.Core.Events;
using ParasiteShooter.Core.Evolution;
using ParasiteShooter.Core.Immunity;
using ParasiteShooter.Core.Organs;

namespace ParasiteShooter.Core;

/// <summary>State of a run.</summary>
public enum RunPhase
{
    /// <summary>The simulation is running.</summary>
    Playing,

    /// <summary>The organ was conquered.</summary>
    Won,

    /// <summary>The parasite was eliminated.</summary>
    Lost,
}

/// <summary>Read-only view of a run, for controllers and drawing. They can look, but not touch.</summary>
public interface IWorldView
{
    /// <summary>Rules of the organ.</summary>
    OrganRules Rules { get; }

    /// <summary>Walls.</summary>
    TissueMap Map { get; }

    /// <summary>Acid and toxin areas.</summary>
    IReadOnlyList<Zone> Zones { get; }

    /// <summary>The player's character.</summary>
    Parasite Parasite { get; }

    /// <summary>Immune cells alive.</summary>
    IReadOnlyList<Enemy> Enemies { get; }

    /// <summary>Shots in the air.</summary>
    IReadOnlyList<Projectile> Projectiles { get; }

    /// <summary>Nets dropped by guardians.</summary>
    IReadOnlyList<Web> Webs { get; }

    /// <summary>Biomass floating around.</summary>
    IReadOnlyList<Pickup> Pickups { get; }

    /// <summary>Cells to infect (empty in survival).</summary>
    IReadOnlyList<TargetCell> Targets { get; }

    /// <summary>The guardian, while alive.</summary>
    Enemy? Guardian { get; }

    /// <summary>State of the run.</summary>
    RunPhase Phase { get; }

    /// <summary>Seconds simulated.</summary>
    float Time { get; }

    /// <summary>Biomass collected in this run.</summary>
    int Biomass { get; }

    /// <summary>Immune cells destroyed in this run.</summary>
    int Destroyed { get; }
}

/// <summary>
/// The simulation of one run inside one organ: movement, shots, collisions, infection and
/// biomass. What immune cells do is decided by <see cref="ImmuneSystem"/>; when they appear
/// and how the run is won is decided by an <see cref="IDirector"/> (campaign or survival).
/// </summary>
public sealed class World : IWorldView
{
    /// <summary>Longest step simulated at once: after a hiccup the game slows down instead of jumping.</summary>
    public const float MaxStepSeconds = 1f / 30f;

    /// <summary>Speed of the parasite's shots.</summary>
    public const float ShotSpeed = 640f;

    /// <summary>Seconds before the parasite's shots dissolve.</summary>
    public const float ShotLifeSeconds = 0.85f;

    /// <summary>Angle between two shots fired at once, in radians (about 8 degrees).</summary>
    public const float ShotSpread = 0.14f;

    /// <summary>Health lost per second in acid, before the organ's multiplier.</summary>
    public const float AcidDamagePerSecond = 16f;

    /// <summary>Health recovered by infecting a cell.</summary>
    public const float InfectionHeal = 25f;

    /// <summary>Biomass released by an infected cell.</summary>
    public const int InfectionBiomass = 12;

    /// <summary>Shortest distance from the parasite at which new cells may appear: more than half a screen.</summary>
    private const float MinSpawnDistance = 760f;

    private const float MaxSpawnDistance = 1300f;
    private const float PickupPullSpeed = 520f;
    private const float FragmentSpeed = 230f;
    private const float FragmentLifeSeconds = 1.6f;

    /// <summary>
    /// Shots move in two half steps: 640 / 60 / 2 = 5.3 units, less than their radius (6),
    /// so they can never jump over anything.
    /// </summary>
    private const int ShotSubSteps = 2;

    private readonly IEventBus _events;
    private readonly IDirector _director;
    private readonly ImmuneSystem _immunity;
    private readonly List<Enemy> _enemies = new();
    private readonly List<Projectile> _projectiles = new();
    private readonly List<Web> _webs = new();
    private readonly List<Pickup> _pickups = new();
    private readonly List<TargetCell> _targets;
    private int _beats;

    /// <summary>Starts a run.</summary>
    /// <param name="rules">Rules of the organ.</param>
    /// <param name="layout">Generated map.</param>
    /// <param name="genome">Upgrades of the parasite.</param>
    /// <param name="director">Decides the spawns and the victory.</param>
    /// <param name="events">Where everything that happens is announced.</param>
    /// <param name="seed">Seed of the random choices of this run.</param>
    public World(OrganRules rules, OrganLayout layout, Genome genome, IDirector director, IEventBus events, int seed)
    {
        Rules = rules;
        Map = layout.Map;
        Zones = layout.Zones;
        Genome = genome;
        Random = new Random(seed);
        Parasite = new Parasite(layout.Start, ParasiteStats.From(genome));
        PathToParasite = new FlowField(Map);
        PathToParasite.SetTarget(Parasite.Position);
        _director = director;
        _events = events;
        _immunity = new ImmuneSystem(this, events);
        _targets = director.UsesTargets
            ? layout.Targets.Select(position => new TargetCell(position)).ToList()
            : new List<TargetCell>();
        foreach (var position in layout.Biomass)
        {
            _pickups.Add(new Pickup(position, 4));
        }
    }

    /// <inheritdoc />
    public OrganRules Rules { get; }

    /// <inheritdoc />
    public TissueMap Map { get; }

    /// <inheritdoc />
    public IReadOnlyList<Zone> Zones { get; }

    /// <inheritdoc />
    public Parasite Parasite { get; }

    /// <inheritdoc />
    public IReadOnlyList<Enemy> Enemies => _enemies;

    /// <inheritdoc />
    public IReadOnlyList<Projectile> Projectiles => _projectiles;

    /// <inheritdoc />
    public IReadOnlyList<Web> Webs => _webs;

    /// <inheritdoc />
    public IReadOnlyList<Pickup> Pickups => _pickups;

    /// <inheritdoc />
    public IReadOnlyList<TargetCell> Targets => _targets;

    /// <inheritdoc />
    public Enemy? Guardian => _enemies.Find(enemy => enemy.Guardian is not null);

    /// <inheritdoc />
    public RunPhase Phase { get; private set; }

    /// <inheritdoc />
    public float Time { get; private set; }

    /// <inheritdoc />
    public int Biomass { get; private set; }

    /// <inheritdoc />
    public int Destroyed { get; private set; }

    /// <summary>Upgrades of the parasite during this run.</summary>
    public Genome Genome { get; }

    /// <summary>The only source of chance of the run, so a seed replays it exactly.</summary>
    internal Random Random { get; }

    /// <summary>True only in the step in which a heartbeat starts pushing.</summary>
    internal bool IsBeatStep { get; private set; }

    /// <summary>Paths of the immune cells to the parasite.</summary>
    internal FlowField PathToParasite { get; }

    /// <summary>Advances the run by one step.</summary>
    /// <param name="deltaSeconds">Step duration; longer than <see cref="MaxStepSeconds"/> is cut.</param>
    /// <param name="command">What the controller wants.</param>
    public void Update(float deltaSeconds, ParasiteCommand command)
    {
        // A director waits, for example, while the player chooses an upgrade between waves.
        if (Phase != RunPhase.Playing || _director.IsWaiting)
        {
            return;
        }

        var step = MathF.Min(deltaSeconds, MaxStepSeconds);
        Time += step;
        AnnounceHeartBeat();
        UpdateParasite(command, step);
        PathToParasite.SetTarget(Parasite.Position);
        _immunity.Update(step);
        UpdateProjectiles(step);
        UpdatePickups(step);
        UpdateInfection(step);
        RemoveFinished();

        if (Parasite.Health <= 0f)
        {
            Finish(won: false);
            return;
        }

        _director.Update(this, step);
    }

    /// <summary>Ends the run. Also used by the debug keys, so they follow the normal path.</summary>
    /// <param name="won">True if the organ was conquered.</param>
    public void Finish(bool won)
    {
        if (Phase != RunPhase.Playing)
        {
            return;
        }

        if (won)
        {
            // The reward still floating around must not be lost with the victory.
            Biomass += _pickups.Where(pickup => !pickup.IsCollected).Sum(pickup => pickup.Amount);
            _pickups.Clear();
        }

        Phase = won ? RunPhase.Won : RunPhase.Lost;
        _events.Publish(new RunEnded(won, Biomass, Destroyed, Time));
    }

    /// <summary>Raises an upgrade during the run (survival).</summary>
    /// <param name="kind">Which upgrade.</param>
    public void Evolve(UpgradeKind kind)
    {
        Genome.Evolve(kind);
        Parasite.Evolve(ParasiteStats.From(Genome));
    }

    /// <summary>Velocity of the fluid at a position.</summary>
    /// <param name="position">World position.</param>
    public Vector2 CurrentAt(Vector2 position) => Rules.Current.VelocityAt(position, Map.Center, Time);

    /// <summary>Adds a common cell somewhere out of sight.</summary>
    /// <param name="kind">Which cell.</param>
    /// <param name="healthMultiplier">Scale of the health, on top of the organ's.</param>
    /// <param name="damageMultiplier">Scale of the damage, on top of the organ's.</param>
    internal void Spawn(EnemyKind kind, float healthMultiplier = 1f, float damageMultiplier = 1f) =>
        _enemies.Add(new Enemy(
            EnemyCatalog.Get(kind),
            FindSpawnPoint(),
            Rules.EnemyHealth * healthMultiplier,
            Rules.EnemyDamage * damageMultiplier));

    /// <summary>Adds a common cell at a position.</summary>
    /// <param name="kind">Which cell.</param>
    /// <param name="position">Where.</param>
    /// <returns>The new cell.</returns>
    internal Enemy SpawnAt(EnemyKind kind, Vector2 position)
    {
        var enemy = new Enemy(EnemyCatalog.Get(kind), position, Rules.EnemyHealth, Rules.EnemyDamage);
        _enemies.Add(enemy);
        return enemy;
    }

    /// <summary>Adds a guardian and announces it.</summary>
    /// <param name="guardian">Which guardian.</param>
    /// <param name="healthMultiplier">Scale of its health.</param>
    /// <param name="damageMultiplier">Scale of its damage, on top of the organ's.</param>
    internal void SpawnGuardian(GuardianSpec guardian, float healthMultiplier = 1f, float damageMultiplier = 1f)
    {
        _enemies.Add(new Enemy(guardian.ToEnemySpec(), FindSpawnPoint(), healthMultiplier, Rules.EnemyDamage * damageMultiplier, guardian));
        _events.Publish(new GuardianAppeared(guardian));
    }

    /// <summary>Adds a shot.</summary>
    /// <param name="projectile">The shot.</param>
    internal void Launch(Projectile projectile) => _projectiles.Add(projectile);

    /// <summary>Drops a net.</summary>
    /// <param name="position">Where.</param>
    internal void DropWeb(Vector2 position) => _webs.Add(new Web(position));

    /// <summary>Hurts the parasite, unless it is still protected.</summary>
    /// <param name="damage">Health to take.</param>
    internal void HurtParasite(float damage)
    {
        if (Parasite.TryHurt(damage))
        {
            _events.Publish(new ParasiteHurt(Parasite.Position, damage));
        }
    }

    /// <summary>Hurts an immune cell and, if it is destroyed, leaves its biomass.</summary>
    /// <param name="enemy">Which cell.</param>
    /// <param name="damage">Health to take.</param>
    internal void HurtEnemy(Enemy enemy, float damage)
    {
        if (enemy.IsDead)
        {
            return;
        }

        enemy.Health -= damage;
        if (enemy.Health > 0f)
        {
            _events.Publish(new EnemyHit(enemy.Position, enemy.Spec.Kind));
            return;
        }

        enemy.IsDead = true;
        Destroyed++;
        DropBiomass(enemy.Position, enemy.Spec.Biomass);
        _events.Publish(new EnemyDestroyed(enemy.Position, enemy.Spec.Kind, enemy.Radius));
    }

    /// <summary>Publishes one event per heartbeat.</summary>
    private void AnnounceHeartBeat()
    {
        var beats = Rules.Current.BeatCount(Time);
        IsBeatStep = beats != _beats;
        if (IsBeatStep)
        {
            _beats = beats;
            _events.Publish(default(HeartBeat));
        }
    }

    /// <summary>Zones, movement and shots of the parasite.</summary>
    private void UpdateParasite(ParasiteCommand command, float step)
    {
        Parasite.IsPoisoned = false;
        Parasite.IsBurning = false;
        foreach (var zone in Zones)
        {
            if (zone.Contains(Parasite.Position))
            {
                Parasite.IsPoisoned |= zone.Kind == ZoneKind.Toxin;
                Parasite.IsBurning |= zone.Kind == ZoneKind.Acid;
            }
        }

        Parasite.IsTangled = false;
        foreach (var web in _webs)
        {
            web.Age += step;
            Parasite.IsTangled |= web.IsActive && Vector2.Distance(web.Position, Parasite.Position) < Web.Radius;
        }

        if (Parasite.IsBurning)
        {
            Parasite.Burn(AcidDamagePerSecond * Rules.EnemyDamage * step);
        }

        Parasite.Move(command, CurrentAt(Parasite.Position) + _immunity.PullOnParasite(), Map, step);
        if (command.Fire && Parasite.CanFire)
        {
            Fire();
        }
    }

    /// <summary>One volley: the shots open like a fan around the aim.</summary>
    private void Fire()
    {
        var stats = Parasite.Stats;
        for (var i = 0; i < stats.Projectiles; i++)
        {
            var angle = (i - (stats.Projectiles - 1) / 2f) * ShotSpread;
            var direction = Vector2.TransformNormal(Parasite.Aim, Matrix3x2.CreateRotation(angle));
            Launch(new Projectile(
                Parasite.Position + direction * Parasite.Radius,
                direction * ShotSpeed,
                stats.Damage,
                fromParasite: true,
                ShotLifeSeconds));
        }

        _events.Publish(new ParasiteFired(Parasite.Position));
        if (Parasite.SpendVenom())
        {
            _events.Publish(new VenomSpent(Parasite.Position));
        }
    }

    /// <summary>Moves every shot and applies its hit.</summary>
    private void UpdateProjectiles(float step)
    {
        var subStep = step / ShotSubSteps;
        foreach (var projectile in _projectiles)
        {
            for (var i = 0; i < ShotSubSteps && projectile.LifeSeconds > 0f; i++)
            {
                projectile.Position += projectile.Velocity * subStep;
                projectile.LifeSeconds -= subStep;
                if (Map.IsSolidAt(projectile.Position) || HitsSomething(projectile))
                {
                    projectile.LifeSeconds = 0f;
                }
            }
        }
    }

    /// <summary>Checks a shot against its possible victims and applies the damage.</summary>
    private bool HitsSomething(Projectile projectile)
    {
        if (!projectile.FromParasite)
        {
            if (!Touches(projectile.Position, projectile.Radius, Parasite.Position, Parasite.Radius))
            {
                return false;
            }

            projectile.Fragments = 0;
            HurtParasite(projectile.Damage);
            return true;
        }

        foreach (var enemy in _enemies)
        {
            if (!enemy.IsDead && Touches(projectile.Position, projectile.Radius, enemy.Position, enemy.Radius))
            {
                // Big cells barely move: the push shrinks with the radius.
                enemy.Knockback += Vector2.Normalize(projectile.Velocity) * (1800f / enemy.Radius);
                HurtEnemy(enemy, projectile.Damage);
                return true;
            }
        }

        return false;
    }

    /// <summary>Replaces the dust balls that ended in this step with a circle of smaller shots.</summary>
    private void BreakDust()
    {
        foreach (var dust in _projectiles.FindAll(projectile => projectile.LifeSeconds <= 0f && projectile.Fragments > 0))
        {
            // One step back: a ball that hit a wall must break in front of it, not inside.
            var center = dust.Position - dust.Velocity * 0.1f;
            for (var i = 0; i < dust.Fragments; i++)
            {
                var direction = Vector2.TransformNormal(Vector2.UnitX, Matrix3x2.CreateRotation(MathF.Tau * i / dust.Fragments));
                Launch(new Projectile(center, direction * FragmentSpeed, dust.Damage, fromParasite: false, FragmentLifeSeconds));
            }

            _events.Publish(new EnemyFired(center));
        }
    }

    /// <summary>Biomass drifts with the current until the parasite attracts it.</summary>
    private void UpdatePickups(float step)
    {
        foreach (var pickup in _pickups)
        {
            var offset = Parasite.Position - pickup.Position;
            var distance = offset.Length();
            pickup.IsAttracted |= distance < Parasite.Stats.MagnetRadius;
            if (distance < Parasite.Radius + pickup.Radius)
            {
                pickup.IsCollected = true;
                Biomass += pickup.Amount;
                _events.Publish(new BiomassCollected(pickup.Position, pickup.Amount));
            }
            else if (pickup.IsAttracted)
            {
                // Goes through walls on purpose: chasing a crumb around a corner is not fun.
                pickup.Position += offset / distance * MathF.Min(distance, PickupPullSpeed * step);
            }
            else
            {
                pickup.Position = Map.Resolve(pickup.Position + CurrentAt(pickup.Position) * 0.5f * step, pickup.Radius);
            }
        }
    }

    /// <summary>Infects the cells near the parasite.</summary>
    private void UpdateInfection(float step)
    {
        foreach (var target in _targets)
        {
            if (target.IsInfected || Vector2.Distance(target.Position, Parasite.Position) > TargetCell.InfectionRadius)
            {
                continue;
            }

            target.Progress = MathF.Min(1f, target.Progress + step / Rules.InfectionSeconds);
            if (target.IsInfected)
            {
                Parasite.Heal(InfectionHeal);
                DropBiomass(target.Position, InfectionBiomass);
                _events.Publish(new CellInfected(target.Position, _targets.Count(cell => cell.IsInfected), _targets.Count));
            }
        }
    }

    /// <summary>Scatters biomass around a point, in pieces of at most five.</summary>
    private void DropBiomass(Vector2 position, int amount)
    {
        while (amount > 0)
        {
            var piece = Math.Min(5, amount);
            amount -= piece;
            var offset = new Vector2(Random.NextSingle() - 0.5f, Random.NextSingle() - 0.5f) * 50f;
            _pickups.Add(new Pickup(Map.Resolve(position + offset, 10f), piece));
        }
    }

    /// <summary>Random open tile far enough to be out of sight, but close enough to matter.</summary>
    private Vector2 FindSpawnPoint()
    {
        var fallback = TissueMap.CenterOf(Map.OpenTiles[0]);
        for (var attempt = 0; attempt < 60; attempt++)
        {
            var candidate = TissueMap.CenterOf(Map.OpenTiles[Random.Next(Map.OpenTiles.Count)]);
            var distance = Vector2.Distance(candidate, Parasite.Position);
            if (distance is >= MinSpawnDistance and <= MaxSpawnDistance
                && !Map.HasLineOfSight(candidate, Parasite.Position))
            {
                return candidate;
            }

            if (distance > Vector2.Distance(fallback, Parasite.Position))
            {
                fallback = candidate;
            }
        }

        return fallback;
    }

    /// <summary>Removes everything that ended in this step, after every loop is done.</summary>
    private void RemoveFinished()
    {
        _enemies.RemoveAll(enemy => enemy.IsDead);
        _webs.RemoveAll(web => web.Age >= Web.LifeSeconds);
        BreakDust();
        _projectiles.RemoveAll(projectile => projectile.LifeSeconds <= 0f);
        _pickups.RemoveAll(pickup => pickup.IsCollected);
    }

    /// <summary>True if two circles overlap. Comparing squares avoids a square root.</summary>
    internal static bool Touches(Vector2 a, float radiusA, Vector2 b, float radiusB)
    {
        var reach = radiusA + radiusB;
        return Vector2.DistanceSquared(a, b) < reach * reach;
    }
}

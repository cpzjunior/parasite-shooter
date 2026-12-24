using System;
using System.Linq;
using System.Numerics;
using ParasiteShooter.Core.Immunity;
using ParasiteShooter.Core.Organs;

namespace ParasiteShooter.Core.Controllers;

/// <summary>How well an autopilot plays.</summary>
/// <param name="AimError">Largest aim error, in radians.</param>
/// <param name="ReactionSeconds">Time between two decisions.</param>
/// <param name="Caution">How much it values keeping away from danger (0 to 1).</param>
/// <param name="SavesVenom">False to hold the trigger all the time, as beginners do.</param>
public sealed record PilotProfile(float AimError, float ReactionSeconds, float Caution, bool SavesVenom = true)
{
    /// <summary>Plays for the first time.</summary>
    public static PilotProfile Beginner { get; } = new(0.4f, 0.45f, 0.35f, SavesVenom: false);

    /// <summary>Knows the rules.</summary>
    public static PilotProfile Average { get; } = new(0.2f, 0.25f, 0.7f);

    /// <summary>Plays well, but is not perfect.</summary>
    public static PilotProfile Expert { get; } = new(0.07f, 0.12f, 1f);
}

/// <summary>
/// Decides when an automatic trigger rests: it stops before the venom runs dry and starts again
/// when a good part is back. Two different limits avoid a stutter of single shots.
/// </summary>
public sealed class TriggerRhythm
{
    private const float RestBelow = 0.1f;
    private const float ResumeAbove = 0.75f;
    private bool _isResting;

    /// <summary>True if it is a good moment to shoot.</summary>
    /// <param name="parasite">The parasite.</param>
    public bool ShouldFire(Parasite parasite)
    {
        _isResting = _isResting ? parasite.Venom < ResumeAbove : parasite.Venom < RestBelow;
        return !_isResting;
    }
}

/// <summary>
/// A player made of code. It is not in the game's menus: the tests and the balance
/// simulations use it to play hundreds of runs in seconds.
/// </summary>
public sealed class AutoPilot : IParasiteController
{
    private readonly PilotProfile _profile;
    private readonly Random _random;
    private readonly float _side;
    private readonly TriggerRhythm _trigger = new();
    private FlowField? _path;
    private TargetCell? _cell;
    private ParasiteCommand _command;
    private float _thinkTimer;

    /// <summary>Creates a pilot.</summary>
    /// <param name="profile">How well it plays.</param>
    /// <param name="seed">Seed of its mistakes.</param>
    public AutoPilot(PilotProfile profile, int seed)
    {
        _profile = profile;
        _random = new Random(seed);
        _side = _random.Next(2) == 0 ? 1f : -1f;
    }

    /// <inheritdoc />
    public ParasiteCommand GetCommand(IWorldView world, float deltaSeconds)
    {
        // Keeping the old decision for a while is what makes it human: no instant reactions.
        _thinkTimer -= deltaSeconds;
        if (_thinkTimer <= 0f)
        {
            _thinkTimer = _profile.ReactionSeconds;
            _command = Think(world);
        }

        return _command;
    }

    /// <summary>Goes to the objective, bends away from danger and shoots the nearest cell.</summary>
    private ParasiteCommand Think(IWorldView world)
    {
        var position = world.Parasite.Position;
        var move = Objective(world) + Danger(world) * (2.2f * _profile.Caution);
        if (move.LengthSquared() > 1f)
        {
            move = Vector2.Normalize(move);
        }

        var target = AutoAim.FindTarget(world);
        if (target is null)
        {
            return new ParasiteCommand(move, Vector2.Zero, false);
        }

        var error = (_random.NextSingle() * 2f - 1f) * _profile.AimError;
        var aim = Vector2.TransformNormal(target.Position - position, Matrix3x2.CreateRotation(error));
        return new ParasiteCommand(move, aim, _trigger.ShouldFire(world.Parasite) || !_profile.SavesVenom);
    }

    /// <summary>Direction to the next thing to do: infect a cell, circle the guardian or collect biomass.</summary>
    private Vector2 Objective(IWorldView world)
    {
        var position = world.Parasite.Position;
        if (_cell is null || _cell.IsInfected)
        {
            // Chosen once: re-choosing the nearest at every decision can swing between two cells forever.
            _cell = world.Targets.Where(target => !target.IsInfected)
                .MinBy(target => Vector2.Distance(target.Position, position));
        }

        if (_cell is { } cell)
        {
            // Close enough: stay inside the infection radius with some room to dodge.
            return Vector2.Distance(cell.Position, position) < TargetCell.InfectionRadius * 0.6f
                ? Vector2.Zero
                : Travel(world, cell.Position);
        }

        if (world.Guardian is { } guardian)
        {
            return Circle(world, guardian);
        }

        var biomass = world.Pickups.MinBy(pickup => Vector2.Distance(pickup.Position, position));
        return biomass is null ? Vector2.Zero : Travel(world, biomass.Position);
    }

    /// <summary>Keeps the guardian in range and moves sideways.</summary>
    private Vector2 Circle(IWorldView world, Enemy guardian)
    {
        var offset = guardian.Position - world.Parasite.Position;
        if (offset.Length() > 380f || !world.Map.HasLineOfSight(world.Parasite.Position, guardian.Position))
        {
            return Travel(world, guardian.Position);
        }

        var direction = Vector2.Normalize(offset);
        var sideways = new Vector2(-direction.Y, direction.X) * _side;
        return sideways * 0.8f - direction * 0.3f;
    }

    /// <summary>Sum of pushes away from cells, shots and acid; nearer things push harder.</summary>
    private static Vector2 Danger(IWorldView world)
    {
        var position = world.Parasite.Position;
        var push = Vector2.Zero;
        foreach (var enemy in world.Enemies)
        {
            push += Away(position, enemy.Position, enemy.Radius + (enemy.Guardian is null ? 150f : 260f));
        }

        foreach (var projectile in world.Projectiles.Where(projectile => !projectile.FromParasite))
        {
            // Sidestep the line of the shot instead of running along it.
            var offset = position - projectile.Position;
            if (offset.LengthSquared() < 160f * 160f && Vector2.Dot(offset, projectile.Velocity) > 0f)
            {
                var direction = Vector2.Normalize(projectile.Velocity);
                var side = offset - direction * Vector2.Dot(offset, direction);
                push += side.LengthSquared() > 1f ? Vector2.Normalize(side) * 0.8f : new Vector2(-direction.Y, direction.X);
            }
        }

        foreach (var web in world.Webs)
        {
            push += Away(position, web.Position, Web.Radius + 30f);
        }

        foreach (var zone in world.Zones)
        {
            push += Away(position, zone.Center, zone.Radius + 40f);
        }

        return push;
    }

    /// <summary>Push away from a point: 1 at its center, 0 at the given distance.</summary>
    private static Vector2 Away(Vector2 position, Vector2 danger, float reach)
    {
        var offset = position - danger;
        var distance = offset.Length();
        return distance >= reach || distance < 0.01f ? Vector2.Zero : offset / distance * (1f - distance / reach);
    }

    /// <summary>Shortest path to a place.</summary>
    private Vector2 Travel(IWorldView world, Vector2 destination)
    {
        _path ??= new FlowField(world.Map, tile => world.Zones.Any(zone => zone.Blocks(tile)));
        _path.SetTarget(destination);
        var direction = _path.DirectionFrom(world.Parasite.Position);

        // Pushed into a zone, or the destination is inside one: go straight and let the push help.
        return direction == Vector2.Zero && Vector2.Distance(destination, world.Parasite.Position) > TissueMap.TileSize
            ? Vector2.Normalize(destination - world.Parasite.Position)
            : direction;
    }
}

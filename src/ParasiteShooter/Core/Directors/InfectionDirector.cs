using System.Linq;
using ParasiteShooter.Core.Immunity;

namespace ParasiteShooter.Core.Directors;

/// <summary>
/// Campaign mode: infect every target cell, then defeat the guardian. The more cells are
/// infected, the faster the defenders come.
/// </summary>
public sealed class InfectionDirector : IDirector
{
    /// <summary>Quiet seconds at the start, to look around.</summary>
    private const float FirstSpawnSeconds = 2.5f;

    /// <summary>Spawns get this much slower while the guardian is the main threat.</summary>
    private const float GuardianCalm = 2.2f;

    private float _timer = FirstSpawnSeconds;
    private int _infected;
    private bool _guardianSent;

    /// <inheritdoc />
    public bool UsesTargets => true;

    /// <inheritdoc />
    public bool IsWaiting => false;

    /// <inheritdoc />
    public void Update(World world, float deltaSeconds)
    {
        if (_guardianSent && world.Guardian is null)
        {
            world.Finish(won: true);
            return;
        }

        var infected = world.Targets.Count(target => target.IsInfected);
        if (infected > _infected)
        {
            _infected = infected;

            // The alarm: every infected cell calls a small group at once.
            for (var i = 0; i < 2; i++)
            {
                SpawnRandom(world);
            }
        }

        if (!_guardianSent && infected == world.Targets.Count)
        {
            _guardianSent = true;
            world.SpawnGuardian(world.Rules.Guardian);
        }

        _timer -= deltaSeconds;
        if (_timer > 0f)
        {
            return;
        }

        var progress = infected / (float)world.Targets.Count;
        _timer = world.Rules.SpawnSeconds * (_guardianSent ? GuardianCalm : 1f - 0.35f * progress);
        if (world.Enemies.Count < world.Rules.MaxAlive)
        {
            SpawnRandom(world);
        }
    }

    /// <summary>Spawns one cell, chosen by the weights of the organ.</summary>
    private static void SpawnRandom(World world)
    {
        var ticket = world.Random.Next(world.Rules.Spawns.Sum(spawn => spawn.Weight));
        foreach (var spawn in world.Rules.Spawns)
        {
            ticket -= spawn.Weight;
            if (ticket < 0)
            {
                world.Spawn(spawn.Kind);
                return;
            }
        }
    }
}

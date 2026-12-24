using System;
using System.Numerics;
using ParasiteShooter.Core.Events;
using ParasiteShooter.Core.Organs;

namespace ParasiteShooter.Core.Immunity;

/// <summary>
/// Decides what every immune cell does in each step. Behaviors are chosen by
/// <see cref="EnemySpec.Behavior"/>, so a new cell with an existing behavior is only a new
/// line in <see cref="EnemyCatalog"/>.
/// </summary>
internal sealed class ImmuneSystem
{
    /// <summary>Reach of a mast cell's explosion.</summary>
    internal const float BurstRadius = 115f;

    /// <summary>Warning before a mast cell explodes: enough time to leave.</summary>
    internal const float FuseSeconds = 0.75f;

    /// <summary>Damage of the explosion to other immune cells: inflammation hurts the body too.</summary>
    internal const float BurstFriendlyDamage = 6f;

    private const float FuseDistance = 85f;
    private const float ShooterDistance = 330f;
    private const float ShooterRange = 520f;
    private const float ShooterSeconds = 1.9f;
    private const float EnemyShotSpeed = 270f;
    private const float WindUpSeconds = 0.6f;
    private const float ChargeSeconds = 0.75f;
    private const float ChargeSpeed = 540f;
    private const float SpiralShotSeconds = 0.09f;
    private const float KnockbackFade = 9f;
    private const int MaxSummoned = 12;
    private const int RingShots = 14;
    private const float BeatFallbackSeconds = 1.2f;
    private const float PullSeconds = 1.7f;
    private const float PullSpeed = 165f;
    private const float PullRange = 620f;
    private const float DustSpeed = 210f;
    private const float DustSeconds = 1.1f;

    private readonly World _world;
    private readonly IEventBus _events;

    /// <summary>Creates the immune system of a run.</summary>
    internal ImmuneSystem(World world, IEventBus events)
    {
        _world = world;
        _events = events;
    }

    /// <summary>Moves every cell and applies its attacks.</summary>
    internal void Update(float step)
    {
        // Guardians may summon cells during the loop: the new ones wait for the next step.
        var count = _world.Enemies.Count;
        for (var i = 0; i < count; i++)
        {
            var enemy = _world.Enemies[i];
            if (enemy.IsDead)
            {
                continue;
            }

            enemy.Age += step;
            var velocity = enemy.Spec.Behavior switch
            {
                EnemyBehavior.Shoot => UpdateShooter(enemy, step),
                EnemyBehavior.Burst => UpdateBurster(enemy, step),
                EnemyBehavior.Guard => UpdateGuardian(enemy, step),
                _ => Pursue(enemy),
            };

            Move(enemy, velocity, i, step);
            TouchParasite(enemy);
        }
    }

    /// <summary>
    /// Speed added to the parasite by a guardian's suction. It is weaker than the parasite's own
    /// speed, so swimming away always works; standing still does not.
    /// </summary>
    internal Vector2 PullOnParasite()
    {
        if (_world.Guardian is not { IsPulling: true } guardian || !CanSee(guardian))
        {
            return Vector2.Zero;
        }

        var offset = guardian.Position - _world.Parasite.Position;
        return offset.LengthSquared() is < 1f or > PullRange * PullRange
            ? Vector2.Zero
            : Vector2.Normalize(offset) * PullSpeed;
    }

    /// <summary>Straight at the parasite when it is visible; otherwise along the shortest path.</summary>
    private Vector2 Pursue(Enemy enemy)
    {
        var offset = _world.Parasite.Position - enemy.Position;
        var direction = CanSee(enemy) && offset.LengthSquared() > 1f
            ? Vector2.Normalize(offset)
            : _world.PathToParasite.DirectionFrom(enemy.Position);
        return direction * enemy.Spec.Speed;
    }

    /// <summary>Approaches until it has a clear shot, backs off when too close, shoots on a timer.</summary>
    private Vector2 UpdateShooter(Enemy enemy, float step)
    {
        enemy.AttackTimer -= step;
        var offset = _world.Parasite.Position - enemy.Position;
        var distance = offset.Length();
        if (distance > ShooterRange || !CanSee(enemy))
        {
            return Pursue(enemy);
        }

        var direction = offset / MathF.Max(1f, distance);
        enemy.Facing = direction;
        if (enemy.AttackTimer <= 0f)
        {
            enemy.AttackTimer = ShooterSeconds;
            Shoot(enemy, direction);
            _events.Publish(new EnemyFired(enemy.Position));
        }

        // A band where it stands still; without it, the cell would tremble around the ideal distance.
        return distance switch
        {
            > ShooterDistance + 40f => direction * enemy.Spec.Speed,
            < ShooterDistance - 60f => -direction * enemy.Spec.Speed,
            _ => Vector2.Zero,
        };
    }

    /// <summary>Lights the fuse near the parasite, then stands still and explodes.</summary>
    private Vector2 UpdateBurster(Enemy enemy, float step)
    {
        if (enemy.Fuse is { } fuse)
        {
            enemy.Fuse = fuse - step;
            if (enemy.Fuse <= 0f)
            {
                Explode(enemy);
            }

            return Vector2.Zero;
        }

        if (Vector2.Distance(enemy.Position, _world.Parasite.Position) < FuseDistance)
        {
            enemy.Fuse = FuseSeconds;
            _events.Publish(new FuseLit(enemy.Position));
        }

        return Pursue(enemy);
    }

    /// <summary>Hurts everything inside the explosion, including other immune cells.</summary>
    private void Explode(Enemy enemy)
    {
        _events.Publish(new Exploded(enemy.Position, BurstRadius));
        if (World.Touches(enemy.Position, BurstRadius, _world.Parasite.Position, Parasite.Radius))
        {
            _world.HurtParasite(enemy.Damage);
        }

        // Exploding is not being destroyed by the parasite: no biomass and no point.
        enemy.IsDead = true;
        foreach (var other in _world.Enemies)
        {
            if (!other.IsDead && World.Touches(enemy.Position, BurstRadius, other.Position, other.Radius))
            {
                _world.HurtEnemy(other, BurstFriendlyDamage);
            }
        }
    }

    /// <summary>Walks after the parasite and repeats its list of attacks.</summary>
    private Vector2 UpdateGuardian(Enemy enemy, float step)
    {
        var guardian = enemy.Guardian!;
        if (enemy.SpiralShots > 0)
        {
            UpdateSpiral(enemy, step);
        }

        if (enemy.IsWaitingForBeat)
        {
            UpdateBeat(enemy, step);
        }

        if (enemy.IsPulling)
        {
            enemy.PullTime -= step;
            return Vector2.Zero;
        }

        if (enemy.IsWindingUp)
        {
            enemy.WindUp -= step;
            if (!enemy.IsWindingUp)
            {
                enemy.ChargeTime = ChargeSeconds;
            }

            return Vector2.Zero;
        }

        if (enemy.IsCharging)
        {
            enemy.ChargeTime -= step;
            return enemy.ChargeDirection * ChargeSpeed;
        }

        enemy.AttackTimer -= step;
        if (enemy.AttackTimer <= 0f && CanSee(enemy))
        {
            // Below half health it hurries: the end of the fight must be the tense part.
            var isWeak = enemy.Health < enemy.MaxHealth / 2f;
            enemy.AttackTimer = guardian.AttackSeconds * (isWeak ? 0.65f : 1f);
            var attacks = isWeak && guardian.AttacksInPairs ? 2 : 1;
            for (var i = 0; i < attacks; i++)
            {
                StartAttack(enemy, guardian.Attacks[enemy.AttackIndex]);
                enemy.AttackIndex = (enemy.AttackIndex + 1) % guardian.Attacks.Count;
            }
        }

        return Pursue(enemy);
    }

    /// <summary>Starts one attack of a guardian.</summary>
    private void StartAttack(Enemy enemy, GuardianAttack attack)
    {
        var offset = _world.Parasite.Position - enemy.Position;
        var direction = offset.LengthSquared() > 1f ? Vector2.Normalize(offset) : Vector2.UnitX;
        switch (attack)
        {
            case GuardianAttack.Charge:
                enemy.WindUp = WindUpSeconds;
                enemy.ChargeDirection = direction;
                enemy.Facing = direction;
                _events.Publish(new GuardianWindUp(enemy.Position));
                break;
            case GuardianAttack.Ring:
                ShootRing(enemy, direction);
                break;
            case GuardianAttack.Fan:
                for (var i = -2; i <= 2; i++)
                {
                    Shoot(enemy, Rotate(direction, i * 0.2f));
                }

                _events.Publish(new EnemyFired(enemy.Position));
                break;
            case GuardianAttack.Spiral:
                enemy.SpiralShots = 22;
                enemy.SpiralTimer = 0f;
                enemy.SpiralAngle = MathF.Atan2(direction.Y, direction.X);
                break;
            case GuardianAttack.Summon:
                for (var i = 0; i < 3 && _world.Enemies.Count < MaxSummoned; i++)
                {
                    var position = enemy.Position + Rotate(direction, MathF.Tau * i / 3f) * 40f;
                    _world.SpawnAt(i == 0 ? EnemyKind.Neutrophil : EnemyKind.Antibody, _world.Map.Resolve(position, 20f));
                }

                _events.Publish(new EnemyFired(enemy.Position));
                break;
            case GuardianAttack.Web:
                // One on the parasite and one on each side: leaving forward or backward is the way out.
                for (var i = -1; i <= 1; i++)
                {
                    _world.DropWeb(_world.Parasite.Position + Rotate(direction, MathF.PI / 2f) * (i * 1.9f * Web.Radius));
                }

                _events.Publish(new EnemyFired(enemy.Position));
                break;
            case GuardianAttack.Beat:
                enemy.BeatRings = 2;
                enemy.BeatTimer = BeatFallbackSeconds;
                break;
            case GuardianAttack.Dust:
                for (var i = -1; i <= 1; i++)
                {
                    _world.Launch(new Projectile(
                        enemy.Position + direction * enemy.WallRadius,
                        Rotate(direction, i * 0.45f) * DustSpeed,
                        enemy.Damage * 0.5f,
                        fromParasite: false,
                        DustSeconds,
                        fragments: 7));
                }

                _events.Publish(new EnemyFired(enemy.Position));
                break;
            case GuardianAttack.Volley:
                for (var i = 0; i < 4 && _world.Enemies.Count < MaxSummoned; i++)
                {
                    var side = Rotate(direction, (i - 1.5f) * 0.4f);
                    var antibody = _world.SpawnAt(EnemyKind.Antibody, _world.Map.Resolve(enemy.Position + side * 30f, 11f));
                    antibody.Knockback = side * 1100f;
                }

                _events.Publish(new EnemyFired(enemy.Position));
                break;
            case GuardianAttack.Pull:
                enemy.PullTime = PullSeconds;
                enemy.Facing = direction;
                _events.Publish(new GuardianWindUp(enemy.Position));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(attack), attack, "Unknown attack.");
        }
    }

    /// <summary>Shots in every direction, one of them straight at the parasite.</summary>
    private void ShootRing(Enemy enemy, Vector2 direction)
    {
        for (var i = 0; i < RingShots; i++)
        {
            Shoot(enemy, Rotate(direction, MathF.Tau * i / RingShots));
        }

        _events.Publish(new EnemyFired(enemy.Position));
    }

    /// <summary>
    /// Releases the pending rings with the heart. The player hears and feels the beat, so the
    /// attack can be predicted; in organs without a pulse (survival), a timer replaces it.
    /// </summary>
    private void UpdateBeat(Enemy enemy, float step)
    {
        var isBeat = _world.IsBeatStep;
        if (_world.Rules.Current.Kind != CurrentKind.Pulse)
        {
            enemy.BeatTimer -= step;
            isBeat = enemy.BeatTimer <= 0f;
        }

        if (isBeat)
        {
            enemy.BeatRings--;
            enemy.BeatTimer = BeatFallbackSeconds;
            ShootRing(enemy, enemy.Facing);
        }
    }

    /// <summary>Fires the pending shots of a spiral, one at a time.</summary>
    private void UpdateSpiral(Enemy enemy, float step)
    {
        enemy.SpiralTimer -= step;
        while (enemy.SpiralTimer <= 0f && enemy.SpiralShots > 0)
        {
            enemy.SpiralTimer += SpiralShotSeconds;
            enemy.SpiralShots--;
            enemy.SpiralAngle += 0.45f;
            Shoot(enemy, new Vector2(MathF.Cos(enemy.SpiralAngle), MathF.Sin(enemy.SpiralAngle)));

            // One sound every few shots; 22 at once would be noise.
            if (enemy.SpiralShots % 4 == 0)
            {
                _events.Publish(new EnemyFired(enemy.Position));
            }
        }
    }

    /// <summary>Applies own speed, current, knockback and the space between cells.</summary>
    private void Move(Enemy enemy, Vector2 velocity, int index, float step)
    {
        if (velocity.LengthSquared() > 1f && !enemy.IsCharging)
        {
            enemy.Facing = Vector2.Normalize(velocity);
        }

        // Defenders are used to the organ: the current moves them half as much as the parasite.
        velocity += _world.CurrentAt(enemy.Position) * 0.5f + enemy.Knockback + Separation(enemy, index);
        enemy.Knockback *= MathF.Exp(-KnockbackFade * step);
        enemy.Position = _world.Map.Resolve(enemy.Position + velocity * step, enemy.WallRadius);
    }

    /// <summary>Pushes overlapping cells apart, so a crowd does not collapse into one point.</summary>
    private Vector2 Separation(Enemy enemy, int index)
    {
        var push = Vector2.Zero;
        for (var i = 0; i < _world.Enemies.Count; i++)
        {
            var other = _world.Enemies[i];
            if (i == index || !World.Touches(enemy.Position, enemy.Radius, other.Position, other.Radius))
            {
                continue;
            }

            var offset = enemy.Position - other.Position;
            var distance = offset.Length();
            push += distance > 0.01f ? offset / distance * 60f : new Vector2(index % 2 == 0 ? 60f : -60f, 0f);
        }

        // Guardians push the others, but nobody pushes a guardian.
        return enemy.Guardian is null ? push : Vector2.Zero;
    }

    /// <summary>Contact: antibodies stick, mast cells wait for the fuse, everything else hurts.</summary>
    private void TouchParasite(Enemy enemy)
    {
        var parasite = _world.Parasite;
        if (enemy.IsDead || enemy.Spec.Behavior == EnemyBehavior.Burst
            || !World.Touches(enemy.Position, enemy.Radius, parasite.Position, Parasite.Radius))
        {
            return;
        }

        if (enemy.Spec.Behavior == EnemyBehavior.Attach)
        {
            enemy.IsDead = true;
            parasite.Attach();
            _world.HurtParasite(enemy.Damage);
            _events.Publish(new AntibodyAttached(parasite.Position));
            return;
        }

        _world.HurtParasite(enemy.Damage);
    }

    /// <summary>Launches one shot from the edge of the body.</summary>
    private void Shoot(Enemy enemy, Vector2 direction)
    {
        // Guardian contact hurts a lot; its shots come in dozens, so each one hurts less.
        var damage = enemy.Guardian is null ? enemy.Damage : enemy.Damage * 0.5f;
        _world.Launch(new Projectile(
            enemy.Position + direction * enemy.WallRadius,
            direction * EnemyShotSpeed,
            damage,
            fromParasite: false,
            lifeSeconds: 3f));
    }

    /// <summary>True if there is no wall between the cell and the parasite.</summary>
    private bool CanSee(Enemy enemy) => _world.Map.HasLineOfSight(enemy.Position, _world.Parasite.Position);

    /// <summary>Rotates a direction.</summary>
    private static Vector2 Rotate(Vector2 direction, float angle) =>
        Vector2.TransformNormal(direction, Matrix3x2.CreateRotation(angle));
}

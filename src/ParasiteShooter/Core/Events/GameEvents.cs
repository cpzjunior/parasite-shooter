using System.Numerics;
using ParasiteShooter.Core.Immunity;

namespace ParasiteShooter.Core.Events;

/// <summary>The parasite fired.</summary>
/// <param name="Position">Where.</param>
public readonly record struct ParasiteFired(Vector2 Position);

/// <summary>The parasite used its last drop of venom and cannot shoot for a moment.</summary>
/// <param name="Position">Where.</param>
public readonly record struct VenomSpent(Vector2 Position);

/// <summary>The parasite lost health at once (contact, shot or explosion; acid is continuous and has no event).</summary>
/// <param name="Position">Where.</param>
/// <param name="Damage">Health lost.</param>
public readonly record struct ParasiteHurt(Vector2 Position, float Damage);

/// <summary>An antibody stuck to the parasite.</summary>
/// <param name="Position">Where.</param>
public readonly record struct AntibodyAttached(Vector2 Position);

/// <summary>A shot hit an immune cell without destroying it.</summary>
/// <param name="Position">Where.</param>
/// <param name="Kind">Which cell.</param>
public readonly record struct EnemyHit(Vector2 Position, EnemyKind Kind);

/// <summary>An immune cell was destroyed.</summary>
/// <param name="Position">Where.</param>
/// <param name="Kind">Which cell.</param>
/// <param name="Radius">Size of the body, for the effect.</param>
public readonly record struct EnemyDestroyed(Vector2 Position, EnemyKind Kind, float Radius);

/// <summary>An immune cell fired.</summary>
/// <param name="Position">Where.</param>
public readonly record struct EnemyFired(Vector2 Position);

/// <summary>A mast cell lit its fuse.</summary>
/// <param name="Position">Where.</param>
public readonly record struct FuseLit(Vector2 Position);

/// <summary>A mast cell exploded.</summary>
/// <param name="Position">Where.</param>
/// <param name="Radius">Reach of the explosion.</param>
public readonly record struct Exploded(Vector2 Position, float Radius);

/// <summary>Biomass was collected.</summary>
/// <param name="Position">Where.</param>
/// <param name="Amount">How much.</param>
public readonly record struct BiomassCollected(Vector2 Position, int Amount);

/// <summary>A target cell was infected.</summary>
/// <param name="Position">Where.</param>
/// <param name="Infected">Cells infected so far.</param>
/// <param name="Total">Cells in the organ.</param>
public readonly record struct CellInfected(Vector2 Position, int Infected, int Total);

/// <summary>A guardian arrived.</summary>
/// <param name="Guardian">Its data.</param>
public readonly record struct GuardianAppeared(GuardianSpec Guardian);

/// <summary>A guardian is about to dash.</summary>
/// <param name="Position">Where.</param>
public readonly record struct GuardianWindUp(Vector2 Position);

/// <summary>A heartbeat started pushing.</summary>
public readonly record struct HeartBeat;

/// <summary>A survival wave started.</summary>
/// <param name="Number">Wave number, from 1.</param>
public readonly record struct WaveStarted(int Number);

/// <summary>A survival wave was cleared.</summary>
/// <param name="Number">Wave number, from 1.</param>
public readonly record struct WaveCleared(int Number);

/// <summary>The run ended.</summary>
/// <param name="Won">True if the organ was conquered.</param>
/// <param name="Biomass">Biomass collected.</param>
/// <param name="Destroyed">Immune cells destroyed.</param>
/// <param name="Seconds">Duration.</param>
public readonly record struct RunEnded(bool Won, int Biomass, int Destroyed, float Seconds);

namespace ParasiteShooter.Core.Directors;

/// <summary>
/// The "game master" of a run: decides when immune cells appear and when the run is won.
/// Campaign and survival share the whole simulation and differ only in their director.
/// </summary>
public interface IDirector
{
    /// <summary>True if the organ's target cells take part in this mode.</summary>
    bool UsesTargets { get; }

    /// <summary>True while the simulation must stand still, waiting for the player.</summary>
    bool IsWaiting { get; }

    /// <summary>Called at the end of every step.</summary>
    /// <param name="world">The run.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    void Update(World world, float deltaSeconds);
}

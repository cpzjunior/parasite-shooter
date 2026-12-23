namespace ParasiteShooter.Core.Controllers;

/// <summary>
/// Whoever drives the parasite: keyboard and mouse, gamepad, or the autopilot used by the
/// balance simulations. The simulation cannot tell them apart.
/// </summary>
public interface IParasiteController
{
    /// <summary>Decides what to do in this step.</summary>
    /// <param name="world">What the controller can see.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    ParasiteCommand GetCommand(IWorldView world, float deltaSeconds);
}

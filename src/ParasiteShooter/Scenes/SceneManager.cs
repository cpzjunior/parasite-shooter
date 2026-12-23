using ParasiteShooter.Rendering;

namespace ParasiteShooter.Scenes;

/// <summary>A screen of the game (menu, options, a run...). Only one is active at a time.</summary>
public interface IScene
{
    /// <summary>True on menu-like screens, where the menu music should play.</summary>
    bool PlaysMenuMusic { get; }

    /// <summary>Called every time the scene becomes active (also when returning to it).</summary>
    void Enter();

    /// <summary>Called when another scene takes its place.</summary>
    void Exit();

    /// <summary>Game logic for one frame.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    void Update(float deltaSeconds);

    /// <summary>Draws one frame.</summary>
    /// <param name="renderer">Where to draw.</param>
    void Draw(Renderer renderer);
}

/// <summary>
/// Simple state machine of screens. Switching is deferred to the next update, so a scene can
/// request a switch in the middle of its own Update without being torn down while running.
/// </summary>
public sealed class SceneManager
{
    private IScene? _current;
    private IScene? _pending;

    /// <summary>The active scene, or null before the first switch is applied.</summary>
    public IScene? Current => _current;

    /// <summary>Schedules a scene to become active at the start of the next update.</summary>
    /// <param name="next">The scene to show.</param>
    public void Switch(IScene next) => _pending = next;

    /// <summary>Applies a pending switch, then updates the active scene.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        ApplyPendingSwitch();
        _current?.Update(deltaSeconds);
    }

    /// <summary>Draws the active scene.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void Draw(Renderer renderer)
    {
        if (_current is null)
        {
            ApplyPendingSwitch();
        }

        _current?.Draw(renderer);
    }

    /// <summary>Exits the old scene and enters the new one.</summary>
    private void ApplyPendingSwitch()
    {
        if (_pending is null)
        {
            return;
        }

        _current?.Exit();
        _current = _pending;
        _pending = null;
        _current.Enter();
    }
}

using ParasiteShooter.Input;
using ParasiteShooter.Localization;
using ParasiteShooter.Rendering;

namespace ParasiteShooter.Scenes;

/// <summary>Convenience base class for scenes, with shortcuts to the shared services.</summary>
public abstract class Scene : IScene
{
    /// <summary>Stores the services for the derived scene.</summary>
    /// <param name="services">Shared game services.</param>
    protected Scene(GameServices services)
    {
        Services = services;
    }

    /// <inheritdoc />
    public virtual bool PlaysMenuMusic => true;

    /// <summary>Shared game services.</summary>
    protected GameServices Services { get; }

    /// <summary>Shortcut to the translations.</summary>
    protected Localizer Text => Services.Localizer;

    /// <summary>Shortcut to the input snapshot.</summary>
    protected InputState Input => Services.Input;

    /// <inheritdoc />
    public virtual void Enter()
    {
    }

    /// <inheritdoc />
    public virtual void Exit()
    {
    }

    /// <inheritdoc />
    public abstract void Update(float deltaSeconds);

    /// <inheritdoc />
    public abstract void Draw(Renderer renderer);
}

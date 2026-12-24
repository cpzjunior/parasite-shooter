using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ParasiteShooter.Audio;
using ParasiteShooter.Core;
using ParasiteShooter.Core.Events;
using ParasiteShooter.Core.Immunity;
using ParasiteShooter.Localization;
using ParasiteShooter.Rendering;
using NVector2 = System.Numerics.Vector2;

namespace ParasiteShooter.Scenes;

/// <summary>
/// Everything the player sees and hears when something happens: sounds, particles, shake and
/// announcements. It only listens to events, so the simulation does not know it exists.
/// </summary>
public sealed class RunEffects : IDisposable
{
    /// <summary>The same sound is not repeated within this time; dozens of hits would be noise.</summary>
    private const float SoundCooldown = 0.045f;

    private const float AnnouncementSeconds = 2.4f;

    private readonly GameServices _services;
    private readonly IWorldView _world;
    private readonly Camera _camera;
    private readonly List<IDisposable> _subscriptions = new();
    private readonly Dictionary<SoundCue, float> _cooldowns = new();
    private float _announcementTime;
    private bool _explainedVenom;

    /// <summary>Starts listening.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="events">Bus of the run.</param>
    /// <param name="world">The run.</param>
    /// <param name="camera">Camera to shake.</param>
    public RunEffects(GameServices services, IEventBus events, IWorldView world, Camera camera)
    {
        _services = services;
        _world = world;
        _camera = camera;

        On<ParasiteFired>(e => Play(SoundCue.Shot, e.Position, Random.Shared.NextSingle() * 0.2f - 0.1f));
        On<VenomSpent>(e =>
        {
            Play(SoundCue.VenomSpent, e.Position);
            if (!_explainedVenom)
            {
                // Once per run: the first time it teaches, the tenth it would only be in the way.
                _explainedVenom = true;
                Announce(Text.Get("run.venomSpent"), Text.Get("run.venomSpent.help"));
            }
        });
        On<EnemyFired>(e => Play(SoundCue.EnemyShot, e.Position));
        On<FuseLit>(e => Play(SoundCue.Fuse, e.Position));
        On<GuardianWindUp>(e => Play(SoundCue.Fuse, e.Position, -0.5f));
        On<HeartBeat>(_ => Play(SoundCue.HeartBeat));
        On<AntibodyAttached>(e => Play(SoundCue.Attached, e.Position));
        On<EnemyHit>(e =>
        {
            Play(SoundCue.EnemyHit, e.Position);
            Particles.Burst(e.Position, 3, 140f, 5f, ColorOf(e.Kind));
        });
        On<EnemyDestroyed>(OnEnemyDestroyed);
        On<ParasiteHurt>(e =>
        {
            Play(SoundCue.Hurt, e.Position);
            Particles.Burst(e.Position, 12, 220f, 6f, services.Renderer.Theme.Danger);
            Shake(5f + e.Damage * 0.25f);
        });
        On<Exploded>(e =>
        {
            Play(SoundCue.Explosion, e.Position);
            Particles.Burst(e.Position, 45, 520f, 14f, CellDrawing.ColorOf(EnemyKind.MastCell));
            Shake(10f);
        });
        On<BiomassCollected>(e => Play(SoundCue.Biomass, e.Position, Math.Min(0.6f, e.Amount * 0.1f)));
        On<CellInfected>(e =>
        {
            Play(SoundCue.CellInfected, e.Position);
            Particles.Burst(e.Position, 35, 320f, 9f, services.PlayerColor);
            Announce(Text.Format("run.cellInfected", e.Infected, e.Total));
        });
        On<GuardianAppeared>(e =>
        {
            Play(SoundCue.GuardianAppeared);
            Announce(Text.Get("run.guardian"), Text.Get($"guardian.{e.Guardian.Id}"));
        });
        On<WaveStarted>(e =>
        {
            Play(SoundCue.WaveStarted);
            Announce(Text.Format("run.wave", e.Number));
        });
        On<RunEnded>(e =>
        {
            Play(e.Won ? SoundCue.Victory : SoundCue.Defeat);
            Particles.Burst(_world.Parasite.Position, 60, 420f, 10f, services.PlayerColor);
        });

        void On<TEvent>(Action<TEvent> handler) => _subscriptions.Add(events.Subscribe(handler));
    }

    /// <summary>Particles in the air.</summary>
    public ParticleSystem Particles { get; } = new();

    /// <summary>Big text in the middle of the screen, or empty.</summary>
    public string Announcement { get; private set; } = string.Empty;

    /// <summary>Smaller line below <see cref="Announcement"/>, or empty.</summary>
    public string AnnouncementDetail { get; private set; } = string.Empty;

    /// <summary>Opacity of the announcement: it fades out at the end.</summary>
    public float AnnouncementOpacity => Math.Clamp(_announcementTime / 0.5f, 0f, 1f);

    private Localizer Text => _services.Localizer;

    /// <summary>Shows a text for a moment, replacing the previous one.</summary>
    /// <param name="title">Big text, already translated.</param>
    /// <param name="detail">Second line, already translated.</param>
    public void Announce(string title, string detail = "")
    {
        Announcement = title;
        AnnouncementDetail = detail;
        _announcementTime = AnnouncementSeconds;
    }

    /// <summary>Advances particles and timers.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        Particles.Update(deltaSeconds);
        _announcementTime = MathF.Max(0f, _announcementTime - deltaSeconds);
        foreach (var cue in _cooldowns.Keys)
        {
            // Changing the value of an existing key is allowed while enumerating.
            _cooldowns[cue] -= deltaSeconds;
        }
    }

    /// <summary>Stops listening.</summary>
    public void Dispose()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
    }

    private void OnEnemyDestroyed(EnemyDestroyed e)
    {
        var isGuardian = e.Kind == EnemyKind.Guardian;
        Play(isGuardian ? SoundCue.Explosion : SoundCue.EnemyDestroyed, e.Position, e.Radius > 25f ? -0.4f : 0f);
        Particles.Burst(e.Position, isGuardian ? 120 : 14, isGuardian ? 600f : 240f, e.Radius * 0.4f, ColorOf(e.Kind));
        if (isGuardian)
        {
            Shake(16f);
        }
    }

    /// <summary>Color of the particles of a cell. Destroyed cells are still listed during the event.</summary>
    private Color ColorOf(EnemyKind kind) =>
        kind == EnemyKind.Guardian && _world.Guardian?.Guardian is { } guardian
            ? CellDrawing.ColorOf(guardian)
            : CellDrawing.ColorOf(kind);

    /// <summary>Shakes the camera, unless the player turned motion effects off.</summary>
    private void Shake(float strength)
    {
        if (_services.Settings.VisualEffects)
        {
            _camera.Shake(strength);
        }
    }

    /// <summary>Plays a sound on the side where it happened.</summary>
    private void Play(SoundCue cue, NVector2? position = null, float pitch = 0f)
    {
        if (_cooldowns.TryGetValue(cue, out var remaining) && remaining > 0f)
        {
            return;
        }

        _cooldowns[cue] = SoundCooldown;
        var pan = position is { } place ? (place.X - _world.Parasite.Position.X) / 900f : 0f;
        _services.Audio.Play(cue, pitch, Math.Clamp(pan, -0.8f, 0.8f));
    }
}

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using NVector2 = System.Numerics.Vector2;

namespace ParasiteShooter.Rendering;

/// <summary>Small circles that fly apart and shrink. Pure decoration: Core does not know they exist.</summary>
public sealed class ParticleSystem
{
    /// <summary>More than this at once would only be noise.</summary>
    private const int MaxParticles = 500;

    private readonly List<Particle> _particles = new();

    /// <summary>Throws particles in every direction.</summary>
    /// <param name="position">World position.</param>
    /// <param name="count">How many.</param>
    /// <param name="speed">Highest speed.</param>
    /// <param name="radius">Highest radius.</param>
    /// <param name="color">Color.</param>
    public void Burst(NVector2 position, int count, float speed, float radius, Color color)
    {
        for (var i = 0; i < count && _particles.Count < MaxParticles; i++)
        {
            var angle = Random.Shared.NextSingle() * MathF.Tau;
            var velocity = new NVector2(MathF.Cos(angle), MathF.Sin(angle)) * (speed * (0.3f + 0.7f * Random.Shared.NextSingle()));
            var life = 0.25f + 0.35f * Random.Shared.NextSingle();
            _particles.Add(new Particle(position, velocity, life, life, radius * (0.4f + 0.6f * Random.Shared.NextSingle()), color));
        }
    }

    /// <summary>Moves every particle and removes the finished ones.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var particle = _particles[i];
            if (particle.Life <= deltaSeconds)
            {
                // The order does not matter, so the last one fills the hole: no shifting of the list.
                _particles[i] = _particles[^1];
                _particles.RemoveAt(_particles.Count - 1);
                continue;
            }

            _particles[i] = particle with
            {
                Position = particle.Position + particle.Velocity * deltaSeconds,
                Velocity = particle.Velocity * MathF.Exp(-4f * deltaSeconds),
                Life = particle.Life - deltaSeconds,
            };
        }
    }

    /// <summary>Draws every particle.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="camera">Visible part of the organ.</param>
    public void Draw(Renderer renderer, Camera camera)
    {
        foreach (var particle in _particles)
        {
            var share = particle.Life / particle.TotalLife;
            renderer.FillCircle(camera.ToScreen(particle.Position), particle.Radius * share, particle.Color * share);
        }
    }

    /// <summary>One particle.</summary>
    private readonly record struct Particle(NVector2 Position, NVector2 Velocity, float Life, float TotalLife, float Radius, Color Color);
}

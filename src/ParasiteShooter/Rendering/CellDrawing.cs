using System;
using Microsoft.Xna.Framework;
using ParasiteShooter.Core;
using ParasiteShooter.Core.Immunity;

namespace ParasiteShooter.Rendering;

/// <summary>
/// Draws every living thing with circles and lines. The shapes copy the real cells in a
/// simplified way, and each kind has its own silhouette, so nobody has to rely on colors.
/// </summary>
public static class CellDrawing
{
    /// <summary>Border of every body: visible over any organ and any theme.</summary>
    private static readonly Color Outline = new(24, 12, 24);

    private static readonly Color Nucleus = new(110, 60, 150);

    /// <summary>Main color of an immune cell, also used by its particles.</summary>
    /// <param name="kind">Which cell.</param>
    public static Color ColorOf(EnemyKind kind) => kind switch
    {
        EnemyKind.Neutrophil => new Color(226, 226, 240),
        EnemyKind.Antibody => new Color(255, 214, 90),
        EnemyKind.Macrophage => new Color(150, 190, 235),
        EnemyKind.TCell => new Color(90, 215, 200),
        EnemyKind.MastCell => new Color(255, 150, 80),
        EnemyKind.Guardian => new Color(240, 90, 110),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown cell."),
    };

    /// <summary>Draws the parasite: a head with one eye and a waving tail.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Center on screen.</param>
    /// <param name="parasite">Its state.</param>
    /// <param name="color">Color chosen by the player.</param>
    /// <param name="time">Seconds, for the animation.</param>
    public static void DrawParasite(Renderer renderer, Vector2 center, Parasite parasite, Color color, float time)
    {
        var aim = new Vector2(parasite.Aim.X, parasite.Aim.Y);
        var side = new Vector2(-aim.Y, aim.X);

        // Blinks while protected, so the player knows that touching a cell is safe for a moment.
        var opacity = parasite.Protection > 0f && time * 12f % 1f < 0.4f ? 0.45f : 1f;

        for (var pass = 0; pass < 2; pass++)
        {
            // First the outline of every part, then the parts: the pieces merge into one body.
            var border = pass == 0 ? 3f : 0f;
            var bodyColor = pass == 0 ? Outline : color;
            for (var i = 5; i >= 1; i--)
            {
                var wave = MathF.Sin(time * 11f - i * 0.9f) * i * 1.6f;
                renderer.FillCircle(center - aim * (i * 7.5f) + side * wave, Parasite.Radius * (0.85f - i * 0.12f) + border, bodyColor * opacity);
            }

            renderer.FillCircle(center, Parasite.Radius + border, bodyColor * opacity);
        }

        renderer.FillCircle(center + aim * 6f, 8f, Color.White * opacity);
        renderer.FillCircle(center + aim * 9f, 4f, Outline * opacity);

        // Attached antibodies orbit the head: count them to know how slow it is.
        for (var i = 0; i < Math.Min(parasite.Antibodies, 8); i++)
        {
            var angle = time * 2f + i * MathF.Tau / 8f;
            DrawAntibody(renderer, center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 24f, angle, 0.7f, false);
        }
    }

    /// <summary>Draws an immune cell.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Center on screen.</param>
    /// <param name="enemy">Its state.</param>
    /// <param name="hurt">True to flash white after a hit.</param>
    /// <param name="time">Seconds, for the animation.</param>
    public static void DrawEnemy(Renderer renderer, Vector2 center, Enemy enemy, bool hurt, float time)
    {
        // Grows into view instead of popping up.
        var growth = MathF.Min(1f, enemy.Age / 0.4f);
        var radius = enemy.Radius * growth;
        var facing = MathF.Atan2(enemy.Facing.Y, enemy.Facing.X);
        var color = hurt ? Color.White : ColorOf(enemy.Spec.Kind);

        switch (enemy.Spec.Kind)
        {
            case EnemyKind.Antibody:
                DrawAntibody(renderer, center, facing, growth, hurt);
                break;
            case EnemyKind.Neutrophil:
                // The nucleus of a real neutrophil has several lobes.
                DrawBody(renderer, center, radius, color);
                for (var i = 0; i < 3; i++)
                {
                    renderer.FillCircle(center + Polar(facing + i * MathF.Tau / 3f, radius * 0.38f), radius * 0.32f, Nucleus);
                }

                break;
            case EnemyKind.Macrophage:
                DrawAmoeba(renderer, center, radius, 7, color, time);
                renderer.FillCircle(center - Polar(facing, radius * 0.25f), radius * 0.4f, Nucleus);
                break;
            case EnemyKind.TCell:
                // Receptors all around and a nucleus that fills almost the whole cell.
                for (var i = 0; i < 8; i++)
                {
                    var angle = facing + i * MathF.Tau / 8f;
                    renderer.DrawLine(center, center + Polar(angle, radius + 7f), 4f, Outline);
                    renderer.FillCircle(center + Polar(angle, radius + 6f), 3.5f, color);
                }

                DrawBody(renderer, center, radius, color);
                renderer.FillCircle(center, radius * 0.62f, Nucleus);
                break;
            case EnemyKind.MastCell:
                DrawMastCell(renderer, center, radius, enemy, color);
                break;
            default:
                DrawGuardian(renderer, center, radius, enemy, color, facing, time);
                break;
        }
    }

    /// <summary>A Y-shaped protein, like the real one.</summary>
    private static void DrawAntibody(Renderer renderer, Vector2 center, float angle, float scale, bool hurt)
    {
        var color = hurt ? Color.White : ColorOf(EnemyKind.Antibody);
        for (var pass = 0; pass < 2; pass++)
        {
            var width = (pass == 0 ? 10f : 5f) * scale;
            var tint = pass == 0 ? Outline : color;
            foreach (var arm in new[] { MathF.PI, 0.7f, -0.7f })
            {
                renderer.DrawLine(center, center + Polar(angle + arm, 12f * scale), width, tint);
            }
        }
    }

    /// <summary>Full of granules that swell while the fuse burns.</summary>
    private static void DrawMastCell(Renderer renderer, Vector2 center, float radius, Enemy enemy, Color color)
    {
        var swelling = 0f;
        if (enemy.Fuse is { } fuse)
        {
            // Faster and faster blinking: understood without reading anything.
            swelling = 1f - fuse / 0.75f;
            color = fuse * (6f + 8f * swelling) % 1f < 0.5f ? Color.White : new Color(255, 70, 50);
        }

        DrawBody(renderer, center, radius * (1f + 0.35f * swelling), color);
        for (var i = 0; i < 7; i++)
        {
            var distance = i == 0 ? 0f : radius * 0.6f;
            renderer.FillCircle(center + Polar(i * MathF.Tau / 6f, distance), radius * (0.2f + 0.12f * swelling), new Color(170, 50, 60));
        }
    }

    /// <summary>A giant amoeba with a crown of spikes; it turns white and shows a line before dashing.</summary>
    private static void DrawGuardian(Renderer renderer, Vector2 center, float radius, Enemy enemy, Color color, float facing, float time)
    {
        if (enemy.IsWindingUp)
        {
            renderer.DrawLine(center, center + Polar(facing, 420f), 10f, new Color(255, 70, 70) * 0.35f);
            color = time * 10f % 1f < 0.5f ? Color.White : color;
        }

        for (var i = 0; i < 12; i++)
        {
            var angle = time * 0.6f + i * MathF.Tau / 12f;
            renderer.DrawLine(center, center + Polar(angle, radius + 14f), 9f, Outline);
            renderer.DrawLine(center, center + Polar(angle, radius + 11f), 4f, color);
        }

        DrawAmoeba(renderer, center, radius * 0.92f, 9, color, time);
        renderer.FillCircle(center, radius * 0.55f, new Color(120, 30, 60));

        // Eyes: a guardian should look at you.
        foreach (var side in new[] { 0.45f, -0.45f })
        {
            var eye = center + Polar(facing + side, radius * 0.5f);
            renderer.FillCircle(eye, radius * 0.17f, Color.White);
            renderer.FillCircle(eye + Polar(facing, radius * 0.06f), radius * 0.08f, Outline);
        }
    }

    /// <summary>A round body with bumps that move slowly.</summary>
    private static void DrawAmoeba(Renderer renderer, Vector2 center, float radius, int bumps, Color color, float time)
    {
        for (var pass = 0; pass < 2; pass++)
        {
            var border = pass == 0 ? 3f : 0f;
            var tint = pass == 0 ? Outline : color;
            for (var i = 0; i < bumps; i++)
            {
                var angle = i * MathF.Tau / bumps;
                var stretch = 0.62f + 0.1f * MathF.Sin(time * 2.5f + i * 1.9f);
                renderer.FillCircle(center + Polar(angle, radius * stretch), radius * 0.38f + border, tint);
            }

            renderer.FillCircle(center, radius * 0.85f + border, tint);
        }
    }

    /// <summary>A round body with its border.</summary>
    private static void DrawBody(Renderer renderer, Vector2 center, float radius, Color color)
    {
        renderer.FillCircle(center, radius + 3f, Outline);
        renderer.FillCircle(center, radius, color);
    }

    /// <summary>Vector from an angle and a length.</summary>
    private static Vector2 Polar(float angle, float length) => new(MathF.Cos(angle) * length, MathF.Sin(angle) * length);
}

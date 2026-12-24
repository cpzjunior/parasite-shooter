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

    /// <summary>Main color of a guardian.</summary>
    /// <param name="guardian">Which guardian.</param>
    public static Color ColorOf(GuardianSpec guardian) => guardian.Id switch
    {
        "GiantNeutrophil" => new Color(232, 232, 245),
        "DustCell" => new Color(158, 152, 166),
        "PeyerSentinel" => new Color(120, 200, 110),
        "KupfferCell" => new Color(214, 140, 80),
        "MicrogliaPrime" => new Color(170, 110, 240),
        _ => ColorOf(EnemyKind.Guardian),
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
        var normal = enemy.Guardian is { } guardian ? ColorOf(guardian) : ColorOf(enemy.Spec.Kind);
        var color = hurt ? Color.White : normal;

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

    /// <summary>
    /// Draws a guardian: the warnings are the same for all, the body is different for each one.
    /// A guardian without its own body gets the spiky amoeba.
    /// </summary>
    private static void DrawGuardian(Renderer renderer, Vector2 center, float radius, Enemy enemy, Color color, float facing, float time)
    {
        if (enemy.IsWindingUp)
        {
            var direction = enemy.ChargeDirection;
            renderer.DrawLine(center, center + new Vector2(direction.X, direction.Y) * 420f, 10f, new Color(255, 70, 70) * 0.35f);
            color = time * 10f % 1f < 0.5f ? Color.White : color;
        }

        if (enemy.IsPulling)
        {
            // Rings that shrink toward the body: the picture of the suction.
            for (var i = 0; i < 4; i++)
            {
                var phase = (time * 1.4f + i * 0.25f) % 1f;
                renderer.DrawArc(center, radius + (1f - phase) * 260f, 1f, 3f, color * (0.7f * phase));
            }
        }

        switch (enemy.Guardian?.Id)
        {
            case "GiantNeutrophil":
                DrawGiantNeutrophil(renderer, center, radius, color, facing, time);
                break;
            case "DustCell":
                DrawDustCell(renderer, center, radius, color, time);
                break;
            case "PeyerSentinel":
                DrawPeyerSentinel(renderer, center, radius, color, time);
                break;
            case "KupfferCell":
                DrawKupfferCell(renderer, center, radius, color, time);
                break;
            case "MicrogliaPrime":
                DrawMicroglia(renderer, center, radius, color, time);
                break;
            default:
                DrawSpikyAmoeba(renderer, center, radius, enemy, color, time);
                break;
        }

        // Eyes: a guardian should look at you.
        foreach (var side in new[] { 0.45f, -0.45f })
        {
            var eye = center + Polar(facing + side, radius * 0.55f);
            renderer.FillCircle(eye, radius * 0.2f, Outline);
            renderer.FillCircle(eye, radius * 0.17f, Color.White);
            renderer.FillCircle(eye + Polar(facing, radius * 0.06f), radius * 0.08f, Outline);
        }
    }

    /// <summary>A crown of spikes; it swells while waiting for the heart to beat.</summary>
    private static void DrawSpikyAmoeba(Renderer renderer, Vector2 center, float radius, Enemy enemy, Color color, float time)
    {
        if (enemy.IsWaitingForBeat)
        {
            radius *= 1.05f + 0.1f * MathF.Sin(time * 14f);
        }

        for (var i = 0; i < 12; i++)
        {
            var angle = time * 0.6f + i * MathF.Tau / 12f;
            renderer.DrawLine(center, center + Polar(angle, radius + 14f), 9f, Outline);
            renderer.DrawLine(center, center + Polar(angle, radius + 11f), 4f, color);
        }

        DrawAmoeba(renderer, center, radius * 0.92f, 9, color, time);
        renderer.FillCircle(center, radius * 0.55f, new Color(120, 30, 60));
    }

    /// <summary>A white cell with a nucleus of five lobes in a chain, dragging threads of its nets.</summary>
    private static void DrawGiantNeutrophil(Renderer renderer, Vector2 center, float radius, Color color, float facing, float time)
    {
        for (var i = 0; i < 5; i++)
        {
            var angle = facing + MathF.PI + (i - 2) * 0.35f + 0.1f * MathF.Sin(time * 4f + i);
            renderer.DrawLine(center, center + Polar(angle, radius + 26f), 3f, color * 0.6f);
        }

        DrawBody(renderer, center, radius, color);
        for (var i = 0; i < 9; i++)
        {
            renderer.FillCircle(center + Polar(i * 2.4f, radius * 0.8f), radius * 0.06f, new Color(200, 150, 190));
        }

        for (var i = 0; i < 5; i++)
        {
            renderer.FillCircle(center + Polar(facing + MathF.PI + (i - 2) * 0.95f, radius * 0.4f), radius * 0.26f, Nucleus);
        }
    }

    /// <summary>A gray amoeba full of swallowed dust, with particles in orbit.</summary>
    private static void DrawDustCell(Renderer renderer, Vector2 center, float radius, Color color, float time)
    {
        DrawAmoeba(renderer, center, radius, 6, color, time * 0.6f);
        for (var i = 0; i < 14; i++)
        {
            renderer.FillCircle(center + Polar(i * 2.4f + time * 0.2f, radius * (0.15f + 0.05f * i)), 3f + i % 4 * 2f, new Color(62, 56, 66));
        }

        for (var i = 0; i < 10; i++)
        {
            var angle = time * (0.8f + 0.1f * (i % 3)) + i * MathF.Tau / 10f;
            renderer.FillCircle(center + Polar(angle, radius + 14f + i % 3 * 8f), 3f + i % 3, color * 0.8f);
        }
    }

    /// <summary>A transparent dome with small immune cells waiting inside.</summary>
    private static void DrawPeyerSentinel(Renderer renderer, Vector2 center, float radius, Color color, float time)
    {
        for (var i = 0; i < 16; i++)
        {
            var bump = center + Polar(i * MathF.Tau / 16f + time * 0.15f, radius);
            renderer.FillCircle(bump, radius * 0.17f + 3f, Outline);
            renderer.FillCircle(bump, radius * 0.17f, color);
        }

        renderer.FillCircle(center, radius, color);
        renderer.FillCircle(center, radius * 0.86f, Color.Lerp(color, Outline, 0.65f));
        for (var i = 0; i < 8; i++)
        {
            var place = center + Polar(i * 2.4f - time * 0.5f, radius * (0.2f + 0.06f * i));
            renderer.FillCircle(place, radius * 0.13f, ColorOf(EnemyKind.Neutrophil));
            renderer.FillCircle(place, radius * 0.07f, Nucleus);
        }
    }

    /// <summary>A star: the real cell also stretches its arms across the vessels of the liver.</summary>
    private static void DrawKupfferCell(Renderer renderer, Vector2 center, float radius, Color color, float time)
    {
        for (var pass = 0; pass < 2; pass++)
        {
            var border = pass == 0 ? 3f : 0f;
            var tint = pass == 0 ? Outline : color;
            for (var arm = 0; arm < 6; arm++)
            {
                var angle = arm * MathF.Tau / 6f + time * 0.35f;
                for (var i = 1; i <= 5; i++)
                {
                    var bend = 0.12f * MathF.Sin(time * 3f + arm - i * 0.6f);
                    renderer.FillCircle(center + Polar(angle + bend, radius * (0.4f + i * 0.2f)), radius * (0.36f - i * 0.055f) + border, tint);
                }
            }

            renderer.FillCircle(center, radius * 0.72f + border, tint);
        }

        renderer.FillCircle(center, radius * 0.42f, new Color(90, 40, 30));
    }

    /// <summary>A small body with long arms that fork, like the branches of real microglia.</summary>
    private static void DrawMicroglia(Renderer renderer, Vector2 center, float radius, Color color, float time)
    {
        for (var pass = 0; pass < 2; pass++)
        {
            var border = pass == 0 ? 6f : 0f;
            var tint = pass == 0 ? Outline : color;
            for (var arm = 0; arm < 8; arm++)
            {
                var angle = arm * MathF.Tau / 8f + 0.12f * MathF.Sin(time * 2f + arm * 1.7f);
                var elbow = center + Polar(angle, radius * 1.05f);
                renderer.DrawLine(center, elbow, 9f + border, tint);
                foreach (var fork in new[] { 0.45f, -0.45f })
                {
                    var tip = elbow + Polar(angle + fork + 0.15f * MathF.Sin(time * 3f + arm), radius * 0.5f);
                    renderer.DrawLine(elbow, tip, 5f + border, tint);
                    renderer.FillCircle(tip, 4f + border / 2f, tint);
                }
            }

            renderer.FillCircle(center, radius * 0.75f + border / 2f, tint);
        }

        renderer.FillCircle(center, radius * 0.45f, new Color(70, 30, 110));
        renderer.FillCircle(center, radius * (0.2f + 0.05f * MathF.Sin(time * 5f)), new Color(255, 120, 220));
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

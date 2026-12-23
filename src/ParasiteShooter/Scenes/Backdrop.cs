using System;
using Microsoft.Xna.Framework;
using ParasiteShooter.Rendering;

namespace ParasiteShooter.Scenes;

/// <summary>Faint cells drifting behind the menus, as seen through a microscope.</summary>
public sealed class Backdrop
{
    private const int CellCount = 26;
    private readonly DriftingCell[] _cells = new DriftingCell[CellCount];
    private readonly int _width;
    private readonly int _height;

    /// <summary>Creates the backdrop for a screen size.</summary>
    /// <param name="width">Virtual screen width.</param>
    /// <param name="height">Virtual screen height.</param>
    public Backdrop(int width, int height)
    {
        _width = width;
        _height = height;

        // A fixed seed: the menu always opens with the same nice arrangement.
        var random = new Random(7);
        for (var i = 0; i < CellCount; i++)
        {
            _cells[i] = new DriftingCell(
                new Vector2(random.NextSingle() * width, random.NextSingle() * height),
                new Vector2(8f + random.NextSingle() * 26f, random.NextSingle() * 16f - 8f),
                16f + random.NextSingle() * 54f);
        }
    }

    /// <summary>Moves the cells; those that leave on one side return on the other.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        for (var i = 0; i < CellCount; i++)
        {
            var cell = _cells[i];
            var position = cell.Position + cell.Velocity * deltaSeconds;
            position.X = Wrap(position.X, _width, cell.Radius);
            position.Y = Wrap(position.Y, _height, cell.Radius);
            _cells[i] = cell with { Position = position };
        }
    }

    /// <summary>Draws the cells, each with a nucleus.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void Draw(Renderer renderer)
    {
        foreach (var cell in _cells)
        {
            renderer.FillCircle(cell.Position, cell.Radius, renderer.Theme.Line * 0.35f);
            renderer.FillCircle(cell.Position, cell.Radius - 4f, renderer.Theme.Background * 0.6f);
            renderer.FillCircle(cell.Position + new Vector2(cell.Radius * 0.15f), cell.Radius * 0.35f, renderer.Theme.Line * 0.4f);
        }
    }

    /// <summary>Teleports a coordinate to the other side once the cell is completely outside.</summary>
    private static float Wrap(float value, float size, float radius)
    {
        var span = size + 2f * radius;
        return value > size + radius ? value - span : value < -radius ? value + span : value;
    }

    /// <summary>One decorative cell.</summary>
    private readonly record struct DriftingCell(Vector2 Position, Vector2 Velocity, float Radius);
}

/// <summary>Drawing helpers shared by every screen.</summary>
public static class ScreenDrawing
{
    /// <summary>Darkens everything drawn so far, for overlays and pause screens.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="amount">0 (no change) to 1 (black).</param>
    public static void Dim(Renderer renderer, float amount = 0.65f) =>
        renderer.FillRect(0f, 0f, renderer.Width, renderer.Height, Color.Black * amount);

    /// <summary>Screen title in the standard position.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="title">Text of the title.</param>
    /// <param name="y">Top of the title.</param>
    public static void DrawTitle(Renderer renderer, string title, float y = 60f) =>
        renderer.DrawFitted(renderer.TitleFont, title, new Vector2(renderer.Width / 2f, y), 1200f, renderer.Theme.Text, scale: 0.8f);

    /// <summary>Small dim text centered near the bottom of the screen (hints, help).</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="y">Top of the text.</param>
    public static void DrawFooter(Renderer renderer, string text, float y = 665f) =>
        renderer.DrawFitted(renderer.UiFont, text, new Vector2(renderer.Width / 2f, y), 1200f, renderer.Theme.TextDim, scale: 0.7f);
}

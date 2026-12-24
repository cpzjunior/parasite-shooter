using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ParasiteShooter.Core;
using ParasiteShooter.Core.Immunity;
using ParasiteShooter.Core.Organs;
using NVector2 = System.Numerics.Vector2;

namespace ParasiteShooter.Rendering;

/// <summary>Draws a run: fluid, tissue, zones, cells, shots and the map in the corner.</summary>
public sealed class OrganDrawing
{
    private const int DecorationCount = 70;
    private const float HurtFlashSeconds = 0.07f;
    private const int MapTile = 4;

    private readonly IWorldView _world;
    private readonly Camera _camera;
    private readonly NVector2[] _decorations = new NVector2[DecorationCount];
    private readonly Dictionary<Enemy, (float Health, float Flash)> _flashes = new();

    /// <summary>Creates the drawing of a run.</summary>
    /// <param name="world">The run.</param>
    /// <param name="camera">Visible part of the organ.</param>
    public OrganDrawing(IWorldView world, Camera camera)
    {
        _world = world;
        _camera = camera;
        for (var i = 0; i < DecorationCount; i++)
        {
            _decorations[i] = new NVector2(Random.Shared.NextSingle(), Random.Shared.NextSingle()) * world.Map.Size;
        }
    }

    /// <summary>Moves the decorations with the current and notices which cells were hit.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        var size = _world.Map.Size;
        for (var i = 0; i < DecorationCount; i++)
        {
            // Faster than the real current: decorations are the player's only way to see it.
            var current = _world.Rules.Current.VelocityAt(_decorations[i], _world.Map.Center, _world.Time);
            var position = _decorations[i] + (current * 1.5f + new NVector2(4f, 3f)) * deltaSeconds;
            _decorations[i] = new NVector2((position.X + size.X) % size.X, (position.Y + size.Y) % size.Y);
        }

        // Comparing health with the previous frame keeps "flash white" out of Core.
        foreach (var enemy in _world.Enemies)
        {
            var (health, flash) = _flashes.TryGetValue(enemy, out var known) ? known : (enemy.Health, 0f);
            _flashes[enemy] = (enemy.Health, enemy.Health < health ? HurtFlashSeconds : MathF.Max(0f, flash - deltaSeconds));
        }

        foreach (var enemy in _flashes.Keys)
        {
            if (enemy.IsDead)
            {
                // Removing during the loop is allowed for dictionaries since .NET Core 3.
                _flashes.Remove(enemy);
            }
        }
    }

    /// <summary>Draws everything inside the organ.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="parasiteColor">Color chosen by the player.</param>
    /// <param name="particles">Drawn between the cells and the shots.</param>
    public void Draw(Renderer renderer, Color parasiteColor, ParticleSystem particles)
    {
        var palette = OrganPalette.Create(_world.Rules.Id, renderer.Theme);
        renderer.FillRect(0f, 0f, renderer.Width, renderer.Height, palette.Floor);
        DrawDecorations(renderer, palette);
        DrawZones(renderer);
        DrawWebs(renderer);
        DrawTissue(renderer, palette);
        DrawTargets(renderer, parasiteColor);

        foreach (var pickup in _world.Pickups)
        {
            if (_camera.IsVisible(pickup.Position, 20f))
            {
                DrawPickup(renderer, pickup);
            }
        }

        foreach (var enemy in _world.Enemies)
        {
            if (_camera.IsVisible(enemy.Position, enemy.Radius + 20f))
            {
                var hurt = _flashes.TryGetValue(enemy, out var flash) && flash.Flash > 0f;
                CellDrawing.DrawEnemy(renderer, _camera.ToScreen(enemy.Position), enemy, hurt, _world.Time);
            }
        }

        if (_world.Phase != RunPhase.Lost)
        {
            CellDrawing.DrawParasite(renderer, _camera.ToScreen(_world.Parasite.Position), _world.Parasite, parasiteColor, _world.Time);
        }

        particles.Draw(renderer, _camera);
        foreach (var projectile in _world.Projectiles)
        {
            var center = _camera.ToScreen(projectile.Position);
            var color = projectile.FromParasite ? parasiteColor : new Color(255, 80, 90);
            if (projectile.Fragments > 0)
            {
                color = new Color(175, 170, 180);
            }

            renderer.FillCircle(center, projectile.Radius + 3f, new Color(24, 12, 24));
            renderer.FillCircle(center, projectile.Radius, color);
            renderer.FillCircle(center, projectile.Radius * 0.5f, Color.White);
        }
    }

    /// <summary>Draws the whole organ in miniature: walls, cells to infect, guardian and parasite.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="right">Right edge on screen.</param>
    /// <param name="top">Top edge on screen.</param>
    /// <param name="parasiteColor">Color chosen by the player.</param>
    public void DrawMap(Renderer renderer, int right, int top, Color parasiteColor)
    {
        var map = _world.Map;
        var area = new Rectangle(right - map.Columns * MapTile, top, map.Columns * MapTile, map.Rows * MapTile);
        renderer.FillRect(area, renderer.Theme.Panel * 0.75f);
        foreach (var tile in map.OpenTiles)
        {
            renderer.FillRect(area.X + tile.Column * MapTile, area.Y + tile.Row * MapTile, MapTile, MapTile, renderer.Theme.Line * 0.9f);
        }

        foreach (var target in _world.Targets)
        {
            Dot(target.Position, 4f, target.IsInfected ? parasiteColor * 0.5f : renderer.Theme.Accent);
        }

        if (_world.Guardian is { } guardian)
        {
            Dot(guardian.Position, 5f, renderer.Theme.Danger);
        }

        Dot(_world.Parasite.Position, 4f, renderer.Theme.Text);

        void Dot(NVector2 position, float radius, Color color) => renderer.FillCircle(
            new Vector2(area.X, area.Y) + new Vector2(position.X, position.Y) / TissueMap.TileSize * MapTile,
            radius,
            color);
    }

    /// <summary>Red blood cells and other particles carried by the current.</summary>
    private void DrawDecorations(Renderer renderer, OrganPalette palette)
    {
        for (var i = 0; i < DecorationCount; i++)
        {
            var radius = 7f + i % 5 * 3f;
            if (!_camera.IsVisible(_decorations[i], radius))
            {
                continue;
            }

            var center = _camera.ToScreen(_decorations[i]);
            renderer.FillCircle(center, radius, palette.Decoration);
            renderer.FillCircle(center, radius * 0.5f, palette.Floor);
        }
    }

    /// <summary>Nets: faint while forming, solid while they hold, fading at the end.</summary>
    private void DrawWebs(Renderer renderer)
    {
        foreach (var web in _world.Webs)
        {
            var center = _camera.ToScreen(web.Position);
            var opacity = web.IsActive ? MathF.Min(1f, Web.LifeSeconds - web.Age) * 0.75f : 0.3f;
            var radius = Web.Radius * MathF.Min(1f, web.Age / Web.FormingSeconds);
            var color = new Color(235, 235, 250) * opacity;
            for (var i = 0; i < 8; i++)
            {
                var angle = i * MathF.Tau / 8f;
                renderer.DrawLine(center, center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius, 2f, color);
            }

            for (var i = 1; i <= 3; i++)
            {
                renderer.DrawArc(center, radius * i / 3f, 1f, 2f, color);
            }
        }
    }

    /// <summary>Acid is yellow and bubbling; toxin is a violet cloud.</summary>
    private void DrawZones(Renderer renderer)
    {
        foreach (var zone in _world.Zones)
        {
            if (!_camera.IsVisible(zone.Center, zone.Radius))
            {
                continue;
            }

            var center = _camera.ToScreen(zone.Center);
            var color = zone.Kind == ZoneKind.Acid ? new Color(205, 225, 40) : new Color(150, 80, 215);
            renderer.FillCircle(center, zone.Radius, color * 0.35f);
            renderer.FillCircle(center, zone.Radius * 0.8f, color * 0.25f);
            renderer.DrawArc(center, zone.Radius, 1f, 3f, color * 0.9f);
            for (var i = 0; i < 6; i++)
            {
                var phase = (_world.Time * 0.6f + i * 0.37f) % 1f;
                var angle = i * 2.4f;
                var position = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (zone.Radius * (0.25f + 0.09f * i));
                renderer.FillCircle(position, 4f + 8f * phase, color * (0.7f * (1f - phase)));
            }
        }
    }

    /// <summary>
    /// Tissue in two passes: the border of every visible tile first, then the inside of every
    /// tile. The second pass covers the borders between neighbors, so only the outline remains.
    /// </summary>
    private void DrawTissue(Renderer renderer, OrganPalette palette)
    {
        var first = TissueMap.TileOf(_camera.ToWorld(Vector2.Zero));
        var last = TissueMap.TileOf(_camera.ToWorld(new Vector2(renderer.Width, renderer.Height)));
        for (var pass = 0; pass < 2; pass++)
        {
            // One tile beyond the screen, because of the bumps and the camera shake.
            for (var column = first.Column - 1; column <= last.Column + 1; column++)
            {
                for (var row = first.Row - 1; row <= last.Row + 1; row++)
                {
                    if (_world.Map.IsSolid(column, row))
                    {
                        DrawTile(renderer, palette, column, row, pass == 0);
                    }
                }
            }
        }
    }

    /// <summary>One tile of tissue with small bumps, so the grid does not show.</summary>
    private void DrawTile(Renderer renderer, OrganPalette palette, int column, int row, bool isBorder)
    {
        var corner = _camera.ToScreen(new NVector2(column, row) * TissueMap.TileSize);
        var center = corner + new Vector2(TissueMap.TileSize / 2f);
        var border = isBorder ? 4f : 0f;
        var color = isBorder ? palette.WallEdge : palette.Wall;
        renderer.FillRect(corner.X - border, corner.Y - border, TissueMap.TileSize + 2f * border, TissueMap.TileSize + 2f * border, color);

        // A number that looks random but is always the same for the same tile.
        var hash = unchecked((uint)(column * 73856093) ^ (uint)(row * 19349663));
        for (var i = 0; i < 4; i++)
        {
            var direction = i switch
            {
                0 => new Vector2(1f, 0f),
                1 => new Vector2(-1f, 0f),
                2 => new Vector2(0f, 1f),
                _ => new Vector2(0f, -1f),
            };
            var slide = (hash >> (i * 4) & 15) / 15f * 30f - 15f;
            var along = new Vector2(direction.Y, direction.X) * slide;
            renderer.FillCircle(center + direction * 22f + along, 15f + border, color);
        }

        if (!isBorder)
        {
            var offset = new Vector2(hash % 23, hash / 23 % 23) - new Vector2(11f);
            renderer.FillCircle(center + offset, 6f + hash % 7, palette.WallEdge * 0.25f);
        }
    }

    /// <summary>Cells to infect: a ring shows the reach and the progress.</summary>
    private void DrawTargets(Renderer renderer, Color parasiteColor)
    {
        foreach (var target in _world.Targets)
        {
            if (!_camera.IsVisible(target.Position, TargetCell.InfectionRadius))
            {
                continue;
            }

            var center = _camera.ToScreen(target.Position);
            var healthy = new Color(255, 190, 200);
            var body = Color.Lerp(healthy, parasiteColor, target.Progress);
            var pulse = 1f + 0.05f * MathF.Sin(_world.Time * (target.IsInfected ? 9f : 3f));
            renderer.FillCircle(center, TargetCell.Radius * pulse + 3f, new Color(24, 12, 24));
            renderer.FillCircle(center, TargetCell.Radius * pulse, body);
            renderer.FillCircle(center, TargetCell.Radius * 0.45f, target.IsInfected ? new Color(24, 12, 24) : new Color(200, 80, 120));

            if (!target.IsInfected)
            {
                renderer.DrawArc(center, TargetCell.InfectionRadius, 1f, 2f, renderer.Theme.Accent * 0.35f);
                renderer.DrawArc(center, TargetCell.InfectionRadius, target.Progress, 6f, parasiteColor);
            }
        }
    }

    /// <summary>Biomass: a bright drop that floats up and down.</summary>
    private void DrawPickup(Renderer renderer, Pickup pickup)
    {
        var center = _camera.ToScreen(pickup.Position);
        center.Y += MathF.Sin(_world.Time * 4f + pickup.Position.X) * 2f;
        renderer.FillCircle(center, pickup.Radius + 2f, new Color(24, 12, 24));
        renderer.FillCircle(center, pickup.Radius, new Color(255, 206, 84));
        renderer.FillCircle(center - new Vector2(pickup.Radius * 0.3f), pickup.Radius * 0.35f, Color.White * 0.8f);
    }
}

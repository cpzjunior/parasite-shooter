using System;
using System.Collections.Generic;
using System.Numerics;

namespace ParasiteShooter.Core.Organs;

/// <summary>Column and row of a tile.</summary>
/// <param name="Column">Column, from the left.</param>
/// <param name="Row">Row, from the top.</param>
public readonly record struct Tile(int Column, int Row);

/// <summary>
/// The inside of an organ as a grid: every tile is either solid tissue or open fluid.
/// Answers the three questions the game asks all the time: is this place solid, where does
/// a circle end up when it touches a wall, and can A see B.
/// </summary>
public sealed class TissueMap
{
    /// <summary>Side of a tile, in world units (one unit is one pixel of the virtual screen).</summary>
    public const float TileSize = 64f;

    private readonly bool[,] _solid;
    private readonly List<Tile> _openTiles = new();

    /// <summary>Creates a map from a grid.</summary>
    /// <param name="solid">True where there is tissue, indexed by column and row.</param>
    public TissueMap(bool[,] solid)
    {
        _solid = solid;
        for (var column = 0; column < Columns; column++)
        {
            for (var row = 0; row < Rows; row++)
            {
                if (!solid[column, row])
                {
                    _openTiles.Add(new Tile(column, row));
                }
            }
        }
    }

    /// <summary>Number of columns.</summary>
    public int Columns => _solid.GetLength(0);

    /// <summary>Number of rows.</summary>
    public int Rows => _solid.GetLength(1);

    /// <summary>Size of the whole map in world units.</summary>
    public Vector2 Size => new(Columns * TileSize, Rows * TileSize);

    /// <summary>Center of the map in world units.</summary>
    public Vector2 Center => Size / 2f;

    /// <summary>Every tile without tissue.</summary>
    public IReadOnlyList<Tile> OpenTiles => _openTiles;

    /// <summary>Tile that contains a position.</summary>
    /// <param name="position">World position.</param>
    public static Tile TileOf(Vector2 position) =>
        new((int)MathF.Floor(position.X / TileSize), (int)MathF.Floor(position.Y / TileSize));

    /// <summary>Center of a tile in world units.</summary>
    /// <param name="tile">The tile.</param>
    public static Vector2 CenterOf(Tile tile) =>
        new((tile.Column + 0.5f) * TileSize, (tile.Row + 0.5f) * TileSize);

    /// <summary>True for tissue and for everything outside the map.</summary>
    /// <param name="column">Column.</param>
    /// <param name="row">Row.</param>
    public bool IsSolid(int column, int row) =>
        column < 0 || row < 0 || column >= Columns || row >= Rows || _solid[column, row];

    /// <summary>True if a position is inside tissue.</summary>
    /// <param name="position">World position.</param>
    public bool IsSolidAt(Vector2 position)
    {
        var tile = TileOf(position);
        return IsSolid(tile.Column, tile.Row);
    }

    /// <summary>
    /// Moves a circle out of the walls it overlaps and returns its new center. The nearest wall
    /// is solved first: on a flat wall made of several tiles, this removes the overlap with the
    /// neighbors as well, so the circle slides without catching on the seams.
    /// </summary>
    /// <param name="center">Center of the circle.</param>
    /// <param name="radius">Radius; must be smaller than half a tile to fit every corridor.</param>
    public Vector2 Resolve(Vector2 center, float radius)
    {
        if (IsSolidAt(center))
        {
            // Should not happen at normal speeds; a hard push is the only way in.
            return NearestOpenCenter(center);
        }

        // Three passes are enough: a circle this small touches at most three walls (a dead end).
        for (var pass = 0; pass < 3; pass++)
        {
            if (!TryFindNearestWall(center, radius, out var wallPoint, out var distance))
            {
                break;
            }

            center = wallPoint + (center - wallPoint) / distance * radius;
        }

        return center;
    }

    /// <summary>True if no tissue blocks the straight line between two points.</summary>
    /// <param name="from">Start of the line.</param>
    /// <param name="to">End of the line.</param>
    public bool HasLineOfSight(Vector2 from, Vector2 to)
    {
        // Sampling is simpler than an exact grid walk; steps of a quarter tile cannot skip a wall,
        // only the tip of a corner, which nobody notices.
        var delta = to - from;
        var steps = (int)MathF.Ceiling(delta.Length() / (TileSize / 4f));
        for (var i = 1; i <= steps; i++)
        {
            if (IsSolidAt(from + delta * (i / (float)steps)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds the closest wall point nearer than a radius.</summary>
    private bool TryFindNearestWall(Vector2 center, float radius, out Vector2 wallPoint, out float distance)
    {
        wallPoint = default;
        distance = radius - 0.001f;
        var found = false;
        var first = TileOf(center - new Vector2(radius));
        var last = TileOf(center + new Vector2(radius));

        for (var column = first.Column; column <= last.Column; column++)
        {
            for (var row = first.Row; row <= last.Row; row++)
            {
                if (!IsSolid(column, row))
                {
                    continue;
                }

                var corner = new Vector2(column, row) * TileSize;
                var closest = Vector2.Clamp(center, corner, corner + new Vector2(TileSize));
                var candidate = Vector2.Distance(center, closest);
                if (candidate < distance && candidate > 0f)
                {
                    distance = candidate;
                    wallPoint = closest;
                    found = true;
                }
            }
        }

        return found;
    }

    /// <summary>Center of the open tile closest to a position.</summary>
    private Vector2 NearestOpenCenter(Vector2 position)
    {
        var best = position;
        var bestDistance = float.MaxValue;
        foreach (var tile in _openTiles)
        {
            var candidate = CenterOf(tile);
            var distance = Vector2.DistanceSquared(candidate, position);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = candidate;
            }
        }

        return best;
    }
}

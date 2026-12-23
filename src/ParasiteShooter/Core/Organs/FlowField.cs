using System;
using System.Collections.Generic;
using System.Numerics;

namespace ParasiteShooter.Core.Organs;

/// <summary>
/// Path finding for a crowd. Instead of one search per immune cell, a single breadth-first
/// search starts at the destination and writes the distance on every tile; each cell then
/// only walks "downhill". Forty hunters cost the same as one.
/// </summary>
public sealed class FlowField
{
    /// <summary>Distance of tiles that cannot be reached.</summary>
    public const int Unreachable = int.MaxValue;

    private readonly TissueMap _map;
    private readonly Func<Tile, bool>? _avoid;
    private readonly int[,] _distance;
    private readonly Queue<Tile> _queue = new();
    private Tile? _target;

    /// <summary>Creates an empty field; call <see cref="SetTarget"/> before using it.</summary>
    /// <param name="map">The map to walk on.</param>
    /// <param name="avoid">Open tiles to treat as walls (for example, acid), or null for none.</param>
    public FlowField(TissueMap map, Func<Tile, bool>? avoid = null)
    {
        _map = map;
        _avoid = avoid;
        _distance = new int[map.Columns, map.Rows];
    }

    /// <summary>Points the field at a position. Does nothing while the target stays on the same tile.</summary>
    /// <param name="position">Destination.</param>
    public void SetTarget(Vector2 position)
    {
        var tile = TissueMap.TileOf(position);
        if (tile == _target || _map.IsSolid(tile.Column, tile.Row))
        {
            return;
        }

        _target = tile;
        Search(tile);
    }

    /// <summary>Steps from a tile to the target, or <see cref="Unreachable"/>.</summary>
    /// <param name="tile">The tile.</param>
    public int DistanceFrom(Tile tile) =>
        _map.IsSolid(tile.Column, tile.Row) ? Unreachable : _distance[tile.Column, tile.Row];

    /// <summary>Unit vector toward the target along the shortest path, or zero on the target's tile.</summary>
    /// <param name="position">Where the walker is.</param>
    public Vector2 DirectionFrom(Vector2 position)
    {
        var tile = TissueMap.TileOf(position);
        var best = DistanceFrom(tile);
        var next = tile;

        for (var dx = -1; dx <= 1; dx++)
        {
            for (var dy = -1; dy <= 1; dy++)
            {
                // A diagonal step needs both sides open; otherwise the walker would cut a corner and get stuck.
                if (_map.IsSolid(tile.Column + dx, tile.Row) || _map.IsSolid(tile.Column, tile.Row + dy))
                {
                    continue;
                }

                var candidate = new Tile(tile.Column + dx, tile.Row + dy);
                var distance = DistanceFrom(candidate);
                if (distance < best)
                {
                    best = distance;
                    next = candidate;
                }
            }
        }

        var offset = TissueMap.CenterOf(next) - position;
        return next == tile || offset.LengthSquared() < 0.01f ? Vector2.Zero : Vector2.Normalize(offset);
    }

    /// <summary>Breadth-first search over the four neighbors of each tile.</summary>
    private void Search(Tile start)
    {
        for (var column = 0; column < _map.Columns; column++)
        {
            for (var row = 0; row < _map.Rows; row++)
            {
                _distance[column, row] = Unreachable;
            }
        }

        _distance[start.Column, start.Row] = 0;
        _queue.Clear();
        _queue.Enqueue(start);
        while (_queue.Count > 0)
        {
            var tile = _queue.Dequeue();
            var next = _distance[tile.Column, tile.Row] + 1;
            Visit(tile.Column - 1, tile.Row, next);
            Visit(tile.Column + 1, tile.Row, next);
            Visit(tile.Column, tile.Row - 1, next);
            Visit(tile.Column, tile.Row + 1, next);
        }
    }

    /// <summary>Writes the distance of a tile the first time it is reached, which is always the shortest.</summary>
    private void Visit(int column, int row, int distance)
    {
        if (!_map.IsSolid(column, row)
            && _distance[column, row] == Unreachable
            && _avoid?.Invoke(new Tile(column, row)) != true)
        {
            _distance[column, row] = distance;
            _queue.Enqueue(new Tile(column, row));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace ParasiteShooter.Core.Organs;

/// <summary>A circular area with a special effect.</summary>
/// <param name="Kind">What it does.</param>
/// <param name="Center">Center in world units.</param>
/// <param name="Radius">Radius in world units.</param>
public sealed record Zone(ZoneKind Kind, Vector2 Center, float Radius)
{
    /// <summary>True if a position is inside the zone.</summary>
    /// <param name="position">World position.</param>
    public bool Contains(Vector2 position) => Vector2.DistanceSquared(position, Center) < Radius * Radius;

    /// <summary>True if a parasite standing on the center of a tile would touch the zone.</summary>
    /// <param name="tile">The tile.</param>
    public bool Blocks(Tile tile) =>
        Vector2.Distance(TissueMap.CenterOf(tile), Center) < Radius + Parasite.Radius;
}

/// <summary>A generated organ: the map and where everything starts.</summary>
/// <param name="Map">Solid and open tiles.</param>
/// <param name="Start">Where the parasite enters.</param>
/// <param name="Targets">Positions of the cells to infect.</param>
/// <param name="Zones">Acid or toxin areas.</param>
/// <param name="Biomass">Positions of the biomass lying around.</param>
public sealed record OrganLayout(
    TissueMap Map,
    Vector2 Start,
    IReadOnlyList<Vector2> Targets,
    IReadOnlyList<Zone> Zones,
    IReadOnlyList<Vector2> Biomass);

/// <summary>
/// Builds organs from a seed. The same seed always gives the same organ, so a save only
/// needs one number and a test can replay an exact map.
/// </summary>
public static class OrganGenerator
{
    /// <summary>Columns of every map.</summary>
    public const int Columns = 40;

    /// <summary>Rows of every map.</summary>
    public const int Rows = 25;

    /// <summary>Smallest part of the map that must be reachable; below it, the map is thrown away.</summary>
    public const float MinimumOpenShare = 0.4f;

    private const int StartColumn = 3;
    private const int MaxAttempts = 100;

    /// <summary>Generates an organ.</summary>
    /// <param name="rules">Rules of the organ.</param>
    /// <param name="seed">Any number.</param>
    public static OrganLayout Generate(OrganRules rules, int seed)
    {
        var random = new Random(seed);
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var solid = rules.Style switch
            {
                MapStyle.Chambers => Chambers(random),
                MapStyle.Folds => Folds(random),
                _ => Cave(random, rules.WallDensity),
            };

            var start = new Tile(StartColumn, rules.Style == MapStyle.Folds ? 3 : Rows / 2);
            Carve(solid, start, 1);
            FillUnreachable(solid, start);

            var map = new TissueMap(solid);
            var rooms = map.OpenTiles.Where(tile => IsRoomy(map, tile)).ToList();
            if (map.OpenTiles.Count >= Columns * Rows * MinimumOpenShare && rooms.Count >= rules.TargetCells * 4)
            {
                return Furnish(rules, map, TissueMap.CenterOf(start), rooms, random);
            }
        }

        throw new InvalidOperationException($"No playable map for {rules.Id} with seed {seed}.");
    }

    /// <summary>
    /// Cellular automaton: random noise, then each tile copies the majority of its neighbors a
    /// few times. Noise melts into smooth caves, which look like living tissue.
    /// </summary>
    private static bool[,] Cave(Random random, float density)
    {
        var solid = new bool[Columns, Rows];
        ForEachInside((column, row) => solid[column, row] = random.NextDouble() < density);
        CloseBorder(solid);

        for (var pass = 0; pass < 4; pass++)
        {
            var next = (bool[,])solid.Clone();
            ForEachInside((column, row) => next[column, row] = CountSolidAround(solid, column, row) >= 5);
            solid = next;
        }

        return solid;
    }

    /// <summary>Four rooms separated by a cross of tissue, with one valve in each arm and a few pillars.</summary>
    private static bool[,] Chambers(Random random)
    {
        var solid = new bool[Columns, Rows];
        CloseBorder(solid);
        var middleColumn = Columns / 2;
        var middleRow = Rows / 2;

        ForEachInside((column, row) =>
        {
            var wall = Math.Abs(column - middleColumn) <= 1 || Math.Abs(row - middleRow) <= 1;
            solid[column, row] = wall;
        });

        // Valves: openings of five tiles, wide enough to fight through.
        foreach (var row in new[] { random.Next(4, 8), random.Next(17, 21) })
        {
            Carve(solid, new Tile(middleColumn, row), 2);
        }

        foreach (var column in new[] { random.Next(4, 15), random.Next(25, 36) })
        {
            Carve(solid, new Tile(column, middleRow), 2);
        }

        for (var i = 0; i < 12; i++)
        {
            var column = random.Next(3, Columns - 4);
            var row = random.Next(3, Rows - 4);
            solid[column, row] = true;
            solid[column + 1, row] = true;
        }

        // The entrance is on the wall between the left chambers: open it to both.
        Carve(solid, new Tile(StartColumn, middleRow), 2);
        return solid;
    }

    /// <summary>Horizontal folds with the passage alternating between the right and the left end.</summary>
    private static bool[,] Folds(Random random)
    {
        var solid = new bool[Columns, Rows];
        CloseBorder(solid);
        var passageOnTheRight = true;

        for (var row = 6; row < Rows - 4; row += 6)
        {
            for (var column = 1; column < Columns - 1; column++)
            {
                var passage = passageOnTheRight ? column >= Columns - 5 : column <= 4;
                solid[column, row] = !passage;
            }

            // One narrow shortcut per fold, so exploring does not mean walking everything twice.
            var shortcut = random.Next(12, Columns - 13);
            solid[shortcut, row] = false;
            solid[shortcut + 1, row] = false;
            passageOnTheRight = !passageOnTheRight;
        }

        // Villi: small bumps growing from the walls.
        for (var column = 6; column < Columns - 6; column++)
        {
            for (var row = 1; row < Rows - 1; row++)
            {
                if (!solid[column, row] && solid[column, row - 1] && row % 6 == 1 && random.NextDouble() < 0.18)
                {
                    solid[column, row] = true;
                }
            }
        }

        return solid;
    }

    /// <summary>Chooses where the cells, zones and biomass go.</summary>
    private static OrganLayout Furnish(OrganRules rules, TissueMap map, Vector2 start, List<Tile> rooms, Random random)
    {
        var targets = SpreadOut(rooms, start, rules.TargetCells);
        var zones = new List<Zone>();
        if (rules.Zone is { } zoneKind)
        {
            foreach (var tile in Shuffled(map.OpenTiles, random))
            {
                if (zones.Count == rules.ZoneCount)
                {
                    break;
                }

                // Never on the entrance or on a cell: standing still there is mandatory.
                var center = TissueMap.CenterOf(tile);
                var radius = 55f + (float)random.NextDouble() * 45f;
                if (Vector2.Distance(center, start) > 350f
                    && targets.All(target => Vector2.Distance(center, target) > radius + 110f)
                    && zones.All(zone => Vector2.Distance(center, zone.Center) > radius + zone.Radius + 60f))
                {
                    zones.Add(new Zone(zoneKind, center, radius));
                    if (!HasCleanPath(map, start, targets, zones))
                    {
                        zones.RemoveAt(zones.Count - 1);
                    }
                }
            }
        }

        var biomass = Shuffled(map.OpenTiles, random)
            .Select(TissueMap.CenterOf)
            .Where(position => Vector2.Distance(position, start) > 200f)
            .Take(rules.BiomassSpots)
            .ToList();

        return new OrganLayout(map, start, targets, zones, biomass);
    }

    /// <summary>
    /// True if every cell can be reached without touching a zone. A hazard the player cannot
    /// avoid is not a challenge, only a tax.
    /// </summary>
    private static bool HasCleanPath(TissueMap map, Vector2 start, List<Vector2> targets, List<Zone> zones)
    {
        var field = new FlowField(map, tile => zones.Any(zone => zone.Blocks(tile)));
        field.SetTarget(start);
        return targets.All(target => field.DistanceFrom(TissueMap.TileOf(target)) != FlowField.Unreachable);
    }

    /// <summary>
    /// Farthest-point sampling: each new cell goes to the place farthest from the entrance and
    /// from the cells already placed, so the player has to visit the whole organ.
    /// </summary>
    private static List<Vector2> SpreadOut(List<Tile> rooms, Vector2 start, int count)
    {
        var chosen = new List<Vector2>();
        for (var i = 0; i < count; i++)
        {
            chosen.Add(rooms
                .Select(TissueMap.CenterOf)
                .MaxBy(position => chosen.Append(start).Min(other => Vector2.DistanceSquared(position, other))));
        }

        return chosen;
    }

    /// <summary>Copy of a list in random order (Fisher-Yates).</summary>
    private static List<Tile> Shuffled(IReadOnlyList<Tile> tiles, Random random)
    {
        var copy = tiles.ToArray();
        random.Shuffle(copy);
        return copy.ToList();
    }

    /// <summary>True if the tile and its eight neighbors are open.</summary>
    private static bool IsRoomy(TissueMap map, Tile tile)
    {
        for (var dx = -1; dx <= 1; dx++)
        {
            for (var dy = -1; dy <= 1; dy++)
            {
                if (map.IsSolid(tile.Column + dx, tile.Row + dy))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Turns pockets the parasite could never enter into tissue.</summary>
    private static void FillUnreachable(bool[,] solid, Tile start)
    {
        var field = new FlowField(new TissueMap(solid));
        field.SetTarget(TissueMap.CenterOf(start));
        var filled = new List<Tile>();
        ForEachInside((column, row) =>
        {
            if (!solid[column, row] && field.DistanceFrom(new Tile(column, row)) == FlowField.Unreachable)
            {
                filled.Add(new Tile(column, row));
            }
        });

        foreach (var tile in filled)
        {
            solid[tile.Column, tile.Row] = true;
        }
    }

    /// <summary>Opens a square around a tile, without touching the border.</summary>
    private static void Carve(bool[,] solid, Tile center, int reach) =>
        ForEachInside((column, row) =>
        {
            if (Math.Abs(column - center.Column) <= reach && Math.Abs(row - center.Row) <= reach)
            {
                solid[column, row] = false;
            }
        });

    /// <summary>Number of solid tiles in the 3x3 block around a tile, itself included.</summary>
    private static int CountSolidAround(bool[,] solid, int column, int row)
    {
        var count = 0;
        for (var dx = -1; dx <= 1; dx++)
        {
            for (var dy = -1; dy <= 1; dy++)
            {
                count += solid[column + dx, row + dy] ? 1 : 0;
            }
        }

        return count;
    }

    /// <summary>Closes the outer ring of tiles.</summary>
    private static void CloseBorder(bool[,] solid)
    {
        for (var column = 0; column < Columns; column++)
        {
            solid[column, 0] = solid[column, Rows - 1] = true;
        }

        for (var row = 0; row < Rows; row++)
        {
            solid[0, row] = solid[Columns - 1, row] = true;
        }
    }

    /// <summary>Visits every tile except the border.</summary>
    private static void ForEachInside(Action<int, int> visit)
    {
        for (var column = 1; column < Columns - 1; column++)
        {
            for (var row = 1; row < Rows - 1; row++)
            {
                visit(column, row);
            }
        }
    }
}

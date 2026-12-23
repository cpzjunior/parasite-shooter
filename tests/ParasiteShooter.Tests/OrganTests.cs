using System;
using System.Linq;
using System.Numerics;
using ParasiteShooter.Core;
using ParasiteShooter.Core.Organs;
using Xunit;

namespace ParasiteShooter.Tests;

public class TissueMapTests
{
    /// <summary>A 10x10 room with a closed border and a pillar at column 5, row 5.</summary>
    private static TissueMap Room()
    {
        var solid = new bool[10, 10];
        for (var i = 0; i < 10; i++)
        {
            solid[i, 0] = solid[i, 9] = solid[0, i] = solid[9, i] = true;
        }

        solid[5, 5] = true;
        return new TissueMap(solid);
    }

    [Fact]
    public void Everything_outside_the_map_is_solid()
    {
        Assert.True(Room().IsSolid(-1, 3));
        Assert.True(Room().IsSolid(3, 10));
        Assert.False(Room().IsSolid(3, 3));
    }

    [Fact]
    public void Circle_is_pushed_out_of_a_wall_and_slides_along_it()
    {
        // 10 units from the left wall (which ends at x = 64), with a radius of 17.
        var resolved = Room().Resolve(new Vector2(74f, 200f), 17f);

        Assert.Equal(81f, resolved.X, 2);
        Assert.Equal(200f, resolved.Y, 2);
    }

    [Fact]
    public void Circle_fits_in_a_corner()
    {
        var resolved = Room().Resolve(new Vector2(70f, 70f), 17f);

        Assert.Equal(81f, resolved.X, 2);
        Assert.Equal(81f, resolved.Y, 2);
    }

    [Fact]
    public void A_wall_blocks_the_line_of_sight()
    {
        var map = Room();
        var left = TissueMap.CenterOf(new Tile(3, 5));

        Assert.False(map.HasLineOfSight(left, TissueMap.CenterOf(new Tile(7, 5))));
        Assert.True(map.HasLineOfSight(left, TissueMap.CenterOf(new Tile(3, 8))));
    }

    [Fact]
    public void Flow_field_walks_around_the_pillar()
    {
        var map = Room();
        var field = new FlowField(map);
        var goal = TissueMap.CenterOf(new Tile(7, 5));
        field.SetTarget(goal);

        var position = TissueMap.CenterOf(new Tile(3, 5));
        for (var i = 0; i < 400 && Vector2.Distance(position, goal) > 40f; i++)
        {
            position = map.Resolve(position + field.DirectionFrom(position) * 4f, 17f);
        }

        Assert.True(Vector2.Distance(position, goal) <= 40f, $"Stopped at {position}");
    }
}

public class CurrentTests
{
    [Fact]
    public void Heartbeat_pushes_outward_only_at_the_end_of_the_period()
    {
        var current = new Current(CurrentKind.Pulse, 200f, 2f);
        var right = new Vector2(500f, 0f);

        Assert.Equal(Vector2.Zero, current.VelocityAt(right, Vector2.Zero, 0.5f));

        // The push lasts the last quarter (1.5 s to 2 s) and peaks in its middle.
        Assert.Equal(200f, current.VelocityAt(right, Vector2.Zero, 1.75f).X, 1);
        Assert.Equal(-200f, current.VelocityAt(-right, Vector2.Zero, 1.75f).X, 1);
    }

    [Fact]
    public void Each_heartbeat_is_counted_once()
    {
        var current = new Current(CurrentKind.Pulse, 200f, 2f);

        Assert.Equal(0, current.BeatCount(1.4f));
        Assert.Equal(1, current.BeatCount(1.6f));
        Assert.Equal(1, current.BeatCount(3.4f));
        Assert.Equal(2, current.BeatCount(3.6f));
    }

    [Fact]
    public void A_full_breath_moves_nothing_on_average()
    {
        var current = new Current(CurrentKind.Breath, 80f, 6f);

        var sum = Enumerable.Range(0, 600).Sum(i => current.VelocityAt(Vector2.One, Vector2.Zero, i * 0.01f).Y);

        Assert.InRange(sum / 600f, -0.5f, 0.5f);
    }
}

public class OrganGeneratorTests
{
    [Fact]
    public void Same_seed_gives_the_same_organ()
    {
        foreach (var rules in OrganCatalog.All)
        {
            var first = OrganGenerator.Generate(rules, 123);
            var second = OrganGenerator.Generate(rules, 123);

            Assert.Equal(first.Map.OpenTiles, second.Map.OpenTiles);
            Assert.Equal(first.Targets, second.Targets);
            Assert.Equal(first.Zones, second.Zones);
            Assert.Equal(first.Biomass, second.Biomass);
        }
    }

    [Fact]
    public void Every_cell_can_be_reached_without_touching_a_zone()
    {
        foreach (var rules in OrganCatalog.All)
        {
            for (var seed = 0; seed < 150; seed++)
            {
                var layout = OrganGenerator.Generate(rules, seed);
                var field = new FlowField(layout.Map, tile => layout.Zones.Any(zone => zone.Blocks(tile)));
                field.SetTarget(layout.Start);

                Assert.Equal(rules.TargetCells, layout.Targets.Distinct().Count());
                Assert.All(layout.Targets, target =>
                    Assert.NotEqual(FlowField.Unreachable, field.DistanceFrom(TissueMap.TileOf(target))));
            }
        }
    }

    [Fact]
    public void Catalog_is_in_the_order_of_the_enum()
    {
        // OrganCatalog.Get uses the enum value as an index.
        Assert.Equal(Enum.GetValues<OrganId>(), OrganCatalog.All.Select(rules => rules.Id));
        Assert.Equal(OrganId.Heart, OrganCatalog.Next(OrganId.Bloodstream));
        Assert.Null(OrganCatalog.Next(OrganId.Brain));
    }
}

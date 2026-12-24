using System;
using System.Linq;
using ParasiteShooter.Core;
using ParasiteShooter.Core.Controllers;
using ParasiteShooter.Core.Directors;
using ParasiteShooter.Core.Events;
using ParasiteShooter.Core.Evolution;
using ParasiteShooter.Core.Organs;
using Xunit;

namespace ParasiteShooter.Tests;

public class EvolutionTests
{
    [Fact]
    public void Every_upgrade_improves_something_at_every_level()
    {
        foreach (var kind in Enum.GetValues<UpgradeKind>())
        {
            var genome = new Genome();
            var previous = ParasiteStats.From(genome);
            for (var level = 1; level <= Genome.MaxLevel; level++)
            {
                genome.Evolve(kind);
                var next = ParasiteStats.From(genome);
                Assert.NotEqual(previous, next);
                previous = next;
            }

            Assert.Null(genome.NextCost(kind));
            Assert.Throws<InvalidOperationException>(() => genome.Evolve(kind));
        }
    }

    [Fact]
    public void Metabolism_also_recharges_faster()
    {
        var genome = new Genome();
        genome.Evolve(UpgradeKind.Metabolism);

        Assert.Equal(ParasiteStats.Base.RechargeSeconds * 0.86f, ParasiteStats.From(genome).RechargeSeconds, 3);
    }

    [Fact]
    public void Buying_needs_enough_biomass()
    {
        var campaign = new CampaignProgress { Biomass = 50 };

        Assert.True(campaign.TryBuy(UpgradeKind.Venom));
        Assert.Equal(10, campaign.Biomass);
        Assert.False(campaign.TryBuy(UpgradeKind.Venom));
        Assert.Equal(1, campaign.Genome.LevelOf(UpgradeKind.Venom));
    }

    [Fact]
    public void Victory_opens_the_next_organ_and_defeat_keeps_half_of_the_biomass()
    {
        var campaign = new CampaignProgress();
        Assert.False(campaign.IsUnlocked(OrganId.Heart));

        Assert.Equal(30, campaign.RecordAttempt(OrganId.Bloodstream, won: false, collected: 60));
        Assert.False(campaign.IsUnlocked(OrganId.Heart));

        Assert.Equal(60, campaign.RecordAttempt(OrganId.Bloodstream, won: true, collected: 60));
        Assert.True(campaign.IsUnlocked(OrganId.Heart));
        Assert.Equal(90, campaign.Biomass);
    }

    [Fact]
    public void Reset_keeps_the_survival_record()
    {
        var campaign = new CampaignProgress { Biomass = 10 };
        campaign.RecordAttempt(OrganId.Bloodstream, won: true, collected: 5);
        Assert.True(campaign.RecordSurvival(8));
        Assert.False(campaign.RecordSurvival(8));

        campaign.Reset();

        Assert.False(campaign.HasStarted);
        Assert.Equal(8, campaign.BestWave);
    }
}

/// <summary>Whole runs played by the autopilot: they protect the balance and the determinism.</summary>
public class AutoPilotTests
{
    private const float Step = 1f / 60f;

    private static World Play(OrganId organ, PilotProfile profile, int seed, Genome? genome = null)
    {
        var rules = OrganCatalog.Get(organ);
        var world = new World(rules, OrganGenerator.Generate(rules, seed), genome ?? new Genome(), new InfectionDirector(), new EventBus(), seed);
        var pilot = new AutoPilot(profile, seed);
        while (world.Phase == RunPhase.Playing && world.Time < 600f)
        {
            world.Update(Step, pilot.GetCommand(world, Step));
        }

        return world;
    }

    [Fact]
    public void Same_seeds_replay_the_same_run()
    {
        var first = Play(OrganId.Lungs, PilotProfile.Average, 5);
        var second = Play(OrganId.Lungs, PilotProfile.Average, 5);

        Assert.Equal(first.Time, second.Time);
        Assert.Equal(first.Parasite.Position, second.Parasite.Position);
        Assert.Equal(first.Destroyed, second.Destroyed);
    }

    [Fact]
    public void First_organ_is_easy_for_a_beginner()
    {
        var wins = Enumerable.Range(0, 40).Count(seed => Play(OrganId.Bloodstream, PilotProfile.Beginner, seed).Phase == RunPhase.Won);

        Assert.True(wins >= 26, $"Only {wins} of 40");
    }

    [Fact]
    public void Brain_is_not_won_without_upgrades_by_a_beginner()
    {
        var wins = Enumerable.Range(0, 20).Count(seed => Play(OrganId.Brain, PilotProfile.Beginner, seed).Phase == RunPhase.Won);

        Assert.True(wins <= 2, $"{wins} of 20");
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using ParasiteShooter.Core.Organs;

namespace ParasiteShooter.Core.Evolution;

/// <summary>
/// Everything saved between sessions: one seed, the biomass, the genome, the conquered organs
/// and the survival record. The maps are not saved, because the seed rebuilds them.
/// </summary>
public sealed class CampaignProgress
{
    /// <summary>Share of the collected biomass kept after a defeat, so a lost attempt still helps.</summary>
    public const float DefeatShare = 0.5f;

    /// <summary>Seed of every map of this campaign.</summary>
    public int Seed { get; set; } = Random.Shared.Next();

    /// <summary>Biomass available to spend.</summary>
    public int Biomass { get; set; }

    /// <summary>Upgrades bought.</summary>
    public Genome Genome { get; set; } = new();

    /// <summary>Organs already taken over.</summary>
    public List<OrganId> Conquered { get; set; } = new();

    /// <summary>Highest survival wave cleared.</summary>
    public int BestWave { get; set; }

    /// <summary>True if the host was completely taken over.</summary>
    [JsonIgnore]
    public bool IsComplete => Conquered.Contains(OrganCatalog.All[^1].Id);

    /// <summary>True if the campaign has anything to lose with a reset.</summary>
    [JsonIgnore]
    public bool HasStarted => Biomass > 0 || Conquered.Count > 0 || Genome.Levels.Count > 0;

    /// <summary>The first organ is always open; the others need the previous one.</summary>
    /// <param name="organ">Which organ.</param>
    public bool IsUnlocked(OrganId organ) => organ == 0 || Conquered.Contains(organ - 1);

    /// <summary>Records the end of an attempt and returns the biomass earned.</summary>
    /// <param name="organ">Organ that was played.</param>
    /// <param name="won">True if it was conquered.</param>
    /// <param name="collected">Biomass collected during the attempt.</param>
    public int RecordAttempt(OrganId organ, bool won, int collected)
    {
        var earned = won ? collected : (int)(collected * DefeatShare);
        Biomass += earned;
        if (won && !Conquered.Contains(organ))
        {
            Conquered.Add(organ);
        }

        return earned;
    }

    /// <summary>Buys one level of an upgrade.</summary>
    /// <param name="kind">Which upgrade.</param>
    /// <returns>False if there is not enough biomass or the upgrade is at the top.</returns>
    public bool TryBuy(UpgradeKind kind)
    {
        if (Genome.NextCost(kind) is not { } cost || cost > Biomass)
        {
            return false;
        }

        Biomass -= cost;
        Genome.Evolve(kind);
        return true;
    }

    /// <summary>Records a survival run.</summary>
    /// <param name="wavesCleared">Waves cleared.</param>
    /// <returns>True for a new record.</returns>
    public bool RecordSurvival(int wavesCleared)
    {
        if (wavesCleared <= BestWave)
        {
            return false;
        }

        BestWave = wavesCleared;
        return true;
    }

    /// <summary>Starts the campaign over with new maps. The survival record stays.</summary>
    public void Reset()
    {
        Seed = Random.Shared.Next();
        Biomass = 0;
        Genome = new Genome();
        Conquered = new List<OrganId>();
    }

    /// <summary>Fixes values that may have been hand-edited or saved by an older version.</summary>
    public void Sanitize()
    {
        Biomass = Math.Max(0, Biomass);
        BestWave = Math.Max(0, BestWave);
        Genome ??= new Genome();
        Genome.Sanitize();
        Conquered = (Conquered ?? new List<OrganId>()).Where(Enum.IsDefined).Distinct().ToList();
    }
}

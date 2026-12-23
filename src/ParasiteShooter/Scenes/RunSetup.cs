using ParasiteShooter.Core;
using ParasiteShooter.Core.Directors;
using ParasiteShooter.Core.Events;
using ParasiteShooter.Core.Evolution;
using ParasiteShooter.Core.Organs;

namespace ParasiteShooter.Scenes;

/// <summary>Ways to play.</summary>
public enum RunMode
{
    /// <summary>Infect the cells of an organ and defeat its guardian.</summary>
    Campaign,

    /// <summary>Resist endless waves.</summary>
    Survival,
}

/// <summary>What to play, chosen on the menus.</summary>
/// <param name="Mode">Campaign or survival.</param>
/// <param name="Organ">Where.</param>
public sealed record RunSetup(RunMode Mode, OrganId Organ)
{
    /// <summary>Builds the simulation of this run.</summary>
    /// <param name="progress">Campaign progress: seed and upgrades.</param>
    /// <param name="events">Bus of the run.</param>
    /// <param name="runSeed">Seed of the spawns, new in every attempt.</param>
    /// <returns>The simulation and, in survival, its director (to choose upgrades).</returns>
    public (World World, WaveDirector? Waves) Build(CampaignProgress progress, IEventBus events, int runSeed)
    {
        if (Mode == RunMode.Campaign)
        {
            var rules = OrganCatalog.Get(Organ);
            var layout = OrganGenerator.Generate(rules, OrganCatalog.MapSeed(progress.Seed, Organ));
            return (new World(rules, layout, progress.Genome, new InfectionDirector(), events, runSeed), null);
        }

        // Survival starts from zero (a new genome), so every record was earned the same way.
        var waves = new WaveDirector(events);
        var survivalRules = OrganCatalog.ForSurvival(Organ);
        var arena = OrganGenerator.Generate(survivalRules, runSeed);
        return (new World(survivalRules, arena, new Genome(), waves, events, runSeed), waves);
    }
}

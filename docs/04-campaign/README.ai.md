The campaign has six organs, unlocked in order; each changes one rule. Bloodstream: open caves, steady current, guardian with nets and a dash. Heart: four chambers with valves, outward pulses. Lungs: caves, breathing current, T cells. Intestines: folded corridors, acid, mast cells. Liver: dense caves, toxin clouds. Brain: slow pulses plus toxin, every enemy, a guardian with five attacks, used in pairs below half health. Data lives in `OrganCatalog`.

Maps come from `OrganGenerator.Generate(rules, seed)` with seed = campaign seed + organ index * 7919, so they are identical in every attempt and are never saved; spawn seeds change per attempt. Caves: random fill plus four majority passes of a 3x3 cellular automaton. Guarantees: unreachable pockets are filled, maps under 40% open are rejected, target cells use farthest-point sampling, and a zone is accepted only if every target stays reachable without touching any zone. `OrganGeneratorTests` checks 150 seeds per organ.

Economy: upgrade levels cost 40, 90 and 170 (1,800 in total for 6 upgrades x 3 levels). A defeat keeps 50% of the collected biomass; a victory collects everything on the map. `ParasiteStats.From(genome)` recomputes stats from levels.

Survival: fresh genome, wave size 4 + 2 x wave (60 at most), +15% health and +8% damage per wave, a guardian every 5 waves, one of three upgrades after each wave, 25 health recovered per wave, equal base strength in every organ (`OrganCatalog.ForSurvival`). The record is `CampaignProgress.BestWave` and survives a campaign reset.

Balance reference, 60 simulated campaigns per profile, first-try win percentages as beginner/average/expert: Bloodstream 88/92/97; Heart 53/92/85; Lungs 45/67/87; Intestines 40/67/75; Liver 28/60/70; Brain 12/40/58. Survival median waves: 4/11/22. No campaign got stuck within 12 attempts per organ.

Debug builds: F9 wins a campaign run and F10 loses any run through `World.Finish`; Release builds ignore them.

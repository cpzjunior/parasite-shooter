| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Campaign design

## One new idea per organ

Each organ changes **one** thing, so the player learns it before the next one arrives.

| Organ | Map | What changes | New enemy | Guardian |
|---|---|---|---|---|
| Bloodstream | Open caves | A gentle current | Neutrophil, antibody | Giant Neutrophil |
| Heart | Four chambers | Heartbeats push outward | Macrophage | Cardiac Macrophage |
| Lungs | Caves | The current changes direction | T cell | Dust Cell |
| Intestines | Folded corridors | Acid pools | Mast cell | Peyer's Sentinel |
| Liver | Dense caves | Toxin clouds | All together | Kupffer Cell |
| Brain | Open caves | Slow pulses and toxins | All together | Microglia Prime |

Every guardian has its own body, size and signature attack
([chapter 2](../02-simulation/README.md#behaviors)). The first one alternates only two attacks;
the last one has five and, when weak, uses them in pairs.

## Maps from a number

Maps are not drawn by hand or saved. `OrganGenerator` builds them from a seed:

```csharp
MapSeed = campaignSeed + (int)organ * 7919
```

The same campaign always has the same organs, so a defeat teaches the player something about
the map. Resetting the campaign draws a new seed. Enemies use another seed, new in each
attempt, so the map is familiar but the fight is not.

**Caves** use a cellular automaton. Each tile starts as tissue with a chance of about 40%.
Then, four times, every tile becomes what most of its 3x3 neighborhood is. Random noise melts
into smooth caves.

**The heart** is built with rules: a cross of tissue makes four chambers, and each arm of the
cross has one valve. **The intestines** are horizontal folds with the passage alternating
between right and left, plus one narrow shortcut in each.

After building, the generator guarantees that the map is fair:

- Pockets that nobody can reach are filled.
- Maps less than 40% open are thrown away, and another one is built.
- Cells to infect are placed with *farthest-point sampling*: each goes to the place farthest
  from the entrance and from the others, so the whole organ matters.
- A zone is only accepted if every cell can still be reached **without touching any zone**.
  A hazard that cannot be avoided is a tax, not a challenge.

`OrganGeneratorTests` checks this for 150 seeds of each organ.

## Evolution

Upgrades cost 40, 90 and 170 biomass, or 300 for all three levels and 1,800 for everything.
Biomass comes from destroyed cells, infected cells, guardians and pieces scattered on the map.

Two decisions avoid frustration:

- A defeat keeps **half** of the biomass, so a lost attempt still makes the next one easier.
- A victory collects everything still floating on the map.

`ParasiteStats.From(genome)` always recalculates the abilities from the levels. Nothing is
added to a stored value, so no bonus can be applied twice.

## Survival

Survival starts without upgrades, so every record was earned the same way. Waves have
`4 + 2 x wave` cells (60 at most), and each wave adds 15% health and 8% damage. Upgrades end
after 18 choices, but the waves keep growing: every run ends some day.

All organs have the same base strength here (`OrganCatalog.ForSurvival`); only the map, the
current and the zones change.

## Balance by simulation

`AutoPilot` plays with three profiles that differ in aim error, reaction time and caution.
Each profile played 200 campaigns, buying upgrades as it could and retrying up to 12 times.
The table shows victories on the first try and, in parentheses, over all attempts:

| | Beginner | Average | Expert |
|---|---|---|---|
| Bloodstream | 85% (84%) | 90% (90%) | 96% (96%) |
| Heart | 63% (73%) | 83% (85%) | 86% (88%) |
| Lungs | 43% (56%) | 79% (82%) | 84% (85%) |
| Intestines | 42% (59%) | 76% (79%) | 78% (82%) |
| Liver | 36% (46%) | 64% (67%) | 76% (77%) |
| Brain | 21% (34%) | 53% (52%) | 64% (63%) |
| Survival: median waves | 4 | 14 | 24 |

How to read it:

- The first organ is easy even for the beginner, the middle organs are close to each other and the brain is clearly the hardest.
- No profile got stuck: every campaign was completed.
- Autopilots are not people. They never explore for fun, and they dodge without anticipation.
  The numbers show whether one organ is harder than another, not how hard it feels.

The simulations also found a real problem. At first, acid could close an intestine corridor
completely, and the autopilot died trying to pass. The guarantee of a clean path was born
there.

## Debug mode

In Debug builds (the default of `dotnet run`), **F9** wins the current campaign run and
**F10** loses any run. Both call `World.Finish`, the same path of a real ending, so the
result, the save and the ending scene can be tested in seconds. Release builds ignore them.

Previous: [3. How-to recipes](../03-how-to/README.md) · Next: [5. Audio](../05-audio/README.md)

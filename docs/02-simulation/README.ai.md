The game runs a fixed 60 Hz step. `World.Update(delta, command)` caps the step at 1/30 s and runs in this order: heartbeat event, parasite (zones, movement, fire), `FlowField.SetTarget`, `ImmuneSystem.Update`, projectiles, pickups, infection, removal of finished objects, defeat check, director. Objects are flagged during the step and removed at the end.

Movement uses step-independent exponential smoothing with responsiveness 14 (90% of top speed in 0.16 s); knockback and camera use the same form. Diagonal input is cut to length 1.

`TissueMap` is a grid of 64-unit tiles; `Resolve` pushes circles out of the nearest wall first, up to three passes, so circles slide over tile seams. Enemies collide with walls using at most radius 28 (`Enemy.MaxWallRadius`), so guardians (radius 50) fit one-tile corridors. Line of sight is sampled every quarter tile.

Shots move at 640 units/s in two sub-steps of 5.3 units, below their radius of 6, which prevents tunneling. Enemy shots move at 270 units/s.

Venom limits shooting: `Parasite.Venom` (0 to 1), 0.05 per volley regardless of `Projectiles`, recharge after 0.4 s without shooting at 1/`ParasiteStats.RechargeSeconds` per second (2 s base, x0.86 per Metabolism level). At zero, `IsDry` blocks shooting until 0.3 and `VenomSpent` is published. `TriggerRhythm` (rest below 0.1, resume above 0.75) drives keyboard-only automatic fire and `AutoPilot` when `PilotProfile.SavesVenom`; the Beginner profile holds the trigger.

`Current.VelocityAt(position, mapCenter, time)` is a pure function with kinds None, Steady (right), Pulse (outward during the last 25% of the period) and Breath (vertical sine). The parasite receives 100%, enemies and biomass 50%, shots 0%.

`FlowField` runs one breadth-first search from the parasite's tile when it changes tile; enemies descend distances, and diagonals need both side tiles open. Enemies with line of sight go straight. An optional predicate treats tiles as walls (used by the generator and the autopilot to avoid zones).

Behaviors: Chase (neutrophil, macrophage), Attach (antibody: 12% slow each, 48% at most, 3.5 s), Shoot (T cell: holds about 270-370 units, shoots every 1.9 s), Burst (mast cell: 0.75 s fuse, radius 115, 6 damage to other cells), Guard (guardians cycle the attacks of `GuardianSpec.Attacks` in order; interval x0.65 below half health; charge has a 0.6 s wind-up). Shared attacks: Charge, Ring, Spiral, Fan, Summon. Signature attacks: Web (three `Web` areas of radius 66, active after 0.6 s for up to 5 s, parasite speed x0.5), Beat (one ring on each of the next two `World.IsBeatStep`; 1.2 s timer without a pulse), Dust (projectiles with `Fragments` = 7), Volley (four antibodies with knockback), Pull (165 units/s toward the guardian for 1.7 s with line of sight). `GuardianSpec.AttacksInPairs` starts two attacks at once below half health.

After a hit the parasite is protected for 0.55 s. Acid is continuous (16/s times the organ's damage multiplier) and ignores protection. Toxin sets speed to 55%.

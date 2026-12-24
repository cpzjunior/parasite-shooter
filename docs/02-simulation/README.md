| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. The life of a frame and the simulation

## The loop

MonoGame calls `Update` 60 times per second (`IsFixedTimeStep`). One frame goes like this:

1. `InputState` takes a snapshot of the devices.
2. `PlayScene` asks the controller for a `ParasiteCommand`.
3. `World.Update` advances the simulation by 1/60 s.
4. Events raised during the step become sounds and particles.
5. `Draw` paints the current state. It never changes it.

The order inside `World.Update` is fixed: heartbeat, parasite, path finding, immune cells,
shots, biomass, infection, removal, director. Dead objects are only marked during the step
and removed at the end, because removing items from a list during a loop over it is a classic
source of bugs.

A step is never longer than 1/30 s. If the computer hiccups, the game slows down for a
moment instead of teleporting everyone through walls.

## Movement that does not depend on the frame rate

The parasite approaches its target speed smoothly:

```csharp
Velocity = Vector2.Lerp(target, Velocity, MathF.Exp(-Responsiveness * deltaSeconds));
```

Why not `Velocity += (target - Velocity) * 0.2f`? Because running that twice in half the time
gives a different result. The exponential does not: `exp(-14/60)` applied twice equals
`exp(-14/30)` applied once. With a responsiveness of 14, the parasite reaches 90% of its top
speed in `ln(10) / 14 = 0.16` seconds: quick, but not robotic.

The knockback of enemies and the camera use the same formula.

## Walls

The map is a grid of 64-unit tiles. To collide a circle with a wall:

1. Look only at the tiles the circle can touch.
2. For each solid tile, find its point closest to the center (`Vector2.Clamp`).
3. If that point is nearer than the radius, push the circle out along the line between them.

The **nearest** wall is solved first. On a flat wall made of many tiles, fixing the nearest
one also fixes its neighbors, so the circle slides without catching on invisible seams.

## Shots and sub-steps

A shot travels at 640 units/s, or 10.7 units per step. Its radius is 6. Moving it all at
once could skip the corner of a wall, so each step is divided in two: 5.3 units is less than
the radius, and nothing can be jumped over. This problem is called *tunneling*.

## Venom: a reason to stop shooting

Without a limit, the best strategy would be to hold the trigger forever, and a button that is
always pressed is not a decision. Each volley uses 5% of the venom, so a full gauge holds 20
volleys, or about 5 seconds.

| Situation | What happens |
|---|---|
| Stops shooting | After 0.4 s the venom starts to come back; from empty to full takes 2 s |
| Runs dry | Shooting is blocked until 30% is back, about 1 s |

The block is the important part. If shooting came back at the first drop, holding the trigger
would still work, only slower. Ammunition on the floor was avoided on purpose: a player without
ammunition in front of a guardian has nothing left to do.

`TriggerRhythm` gives the same patience to the keyboard-only mode and to the autopilot. It rests
below 10% and shoots again above 75%. Using two limits instead of one is called *hysteresis*;
with one, the trigger would stutter around it.

## Currents

`Current` is a pure function: position and time in, velocity out. It keeps no state, so the
drawing code can call it too, and the particles you see always move the way you are pushed.

| Kind | Movement |
|---|---|
| Steady | Constant, to the right |
| Pulse | Outward from the center, during the last quarter of each beat |
| Breath | A sine wave, down and up; on average it moves nothing |

The parasite feels 100% of the current, and immune cells and biomass 50%. Shots ignore it,
so the aim stays predictable.

## Finding the player: one search for everybody

With 18 enemies, 18 separate path searches per frame would be wasteful. `FlowField` turns the
problem around: one breadth-first search starts at the **parasite** and writes the distance
on each tile. Every enemy then steps to the neighbor with the lowest number.

```
4 3 2 3        # = tissue
3 # 1 2        0 = parasite
2 1 0 1
```

The search runs again only when the parasite changes tiles. Enemies with a clear line of
sight skip it and go straight, which looks more natural.

Diagonal steps need both side tiles open. Without this check, cells would try to cut corners
and get stuck.

## Behaviors

| Behavior | Cell | What to learn from it |
|---|---|---|
| Chase | Neutrophil, macrophage | Same code, different numbers |
| Attach | Antibody | A threat that takes speed instead of health |
| Shoot | T cell | Stands still in a band of distances; a single ideal distance would make it tremble |
| Burst | Mast cell | Always warns for 0.75 s, and also hurts its own side |
| Guard | Guardian | A list of attacks in a fixed order, so the player can learn it |

Below half health, guardians wait 35% less between attacks. Before a dash they stop for 0.6 s, flash and
show the direction: a strong attack is fair when it can be read.

Each guardian opens with a signature attack, designed around one question:

| Guardian | Signature | The question it asks |
|---|---|---|
| Giant Neutrophil | Three nets that take half of your speed, 0.6 s after landing | Can you leave in time? |
| Cardiac Macrophage | A ring of shots on each of the next two heartbeats | Can you follow a rhythm? |
| Dust Cell | Slow balls that break into 7 shots | Can you look at two threats at once? |
| Peyer's Sentinel | Four antibodies thrown at you | Can you clean up fast? |
| Kupffer Cell | Suction for 1.7 s, weaker than your own speed | Can you swim the other way? |
| Microglia Prime | Two attacks at once below half health | Can you combine everything? |

The ring of the Cardiac Macrophage does not have its own timer: it waits for the same
`HeartBeat` that pushes the player. In survival the arena may have no pulse, so a 1.2 s timer
replaces it.

## Protection after damage

After a hit, the parasite cannot be hurt for 0.55 s, and it blinks. Without this, touching a
group of five neutrophils would mean five hits in one frame. Acid is the exception: it burns
continuously, and otherwise standing in it would become a shield against everything else.

Previous: [1. Architecture](../01-architecture/README.md) · Next: [3. How-to recipes](../03-how-to/README.md)

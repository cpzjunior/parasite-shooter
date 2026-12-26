| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Architecture

The game separates **what happens** from **how it looks and sounds**. This chapter shows
where each part lives and why.

## The central rule

`Core/` contains the rules of the game and never references MonoGame. It uses only .NET
types such as `System.Numerics.Vector2`. Dependencies point into Core, never out of it.

```
Input ──► Scenes ──► Core ◄── Rendering
             │         │
             ▼         ▼ events
           Audio ◄── RunEffects
```

What this buys:

- **Tests without a window.** `WorldTests` creates a room with one enemy and checks what
  happens after half a second of game time.
- **Simulations.** Hundreds of campaigns run in minutes, which is how the difficulty
  was tuned ([chapter 4](../04-campaign/README.md#balance-by-simulation)).
- **Focus.** To change a rule, you never have to read drawing code.

## Folders

| Folder | Contents |
|---|---|
| `Core/` | `World` (one run), `Parasite`, shots, biomass, target cells |
| `Core/Organs/` | Rules of each organ, map generator, currents, path finding |
| `Core/Immunity/` | Immune cells, guardians and their behaviors |
| `Core/Directors/` | Who decides the spawns and the victory: campaign or survival |
| `Core/Evolution/` | Upgrades and campaign progress |
| `Core/Controllers/` | Controller interface, automatic aim and autopilot |
| `Core/Events/` | Event bus and the list of events |
| `Scenes/` | One class per screen, plus effects and HUD of a run |
| `Rendering/` | Virtual screen, camera, drawing, themes, capture |
| `Input/`, `Audio/`, `UI/`, `Localization/`, `Settings/` | Supporting services |
| `Platform/` | What changes between desktop, browser and Android |
| `ParasiteGame.cs` | Composition root: creates and connects everything |

## Events: talking without knowing who listens

`World` does not play sounds. It publishes facts:

```csharp
_events.Publish(new CellInfected(target.Position, infected, total));
```

`RunEffects` listens and turns the fact into a sound, particles and a message. Adding a
reaction never touches the simulation. It is the same idea as domain events in a business
application, with one difference: here they are synchronous and live only for one run.

Scenes subscribe in `Enter` and unsubscribe in `Exit`. Forgetting the second part would play
every sound twice after returning from the options screen.

## Directors: one simulation, two modes

Campaign and survival share movement, combat and enemies. They differ in two questions: when
do enemies appear, and when does the run end? Those questions belong to an `IDirector`:

- `InfectionDirector` spawns by time, sends the guardian after the last cell and ends the run
  when it dies.
- `WaveDirector` spawns by waves and stops the simulation (`IsWaiting`) while the player
  chooses an upgrade.

A new mode is a new director. There is no `if (mode == Survival)` inside `World`.

## Controllers: intentions, not actions

A controller answers one question per step: what do you want to do?

```csharp
public readonly record struct ParasiteCommand(Vector2 Move, Vector2 Aim, bool Fire);
```

Keyboard, mouse, gamepad, fingers and autopilot return the same command. `World` applies speed limits
and rate of fire, so no device has an advantage and the autopilot cannot cheat. Controllers
receive an `IWorldView`, a read-only interface: they can look, but not touch.

## One game, several platforms

`Platform/IGamePlatform.cs` lists everything that changes between systems: where the saves go,
whether the game can quit, whether it runs in a window, which controls exist.
Scenes ask it questions ("can I quit?") and never check which system they run on.

| Project | Platform class | Saves | Left out |
|---|---|---|---|
| `src/ParasiteShooter` | `DesktopPlatform` | Files | — |
| `src/ParasiteShooter.Web` | `WebPlatform` | The browser's `localStorage` | Captures, "Quit" |
| `src/ParasiteShooter.Android` | `AndroidPlatform` | Files of the app | Captures, window options |

The web and Android projects include the source files of the desktop project, instead of
referencing a library, because each one compiles against a different MonoGame package.

Touch is one more controller. `TouchStick` turns a finger into a direction and knows nothing about parasites;
its center is wherever the thumb lands, because nobody looks at their thumb. `TouchController` uses two of
them. Aiming with a thumb is hard, so while the right one is away it asks `AutoAim`, the same helper of the
keyboard-only scheme: an easy way in that still rewards who learns the second stick.

## Data instead of conditions

The heart is not a class. It is a line in `OrganCatalog` with its map style, current,
enemies and guardian. The simulation reads the numbers and never asks which organ it is in.
Enemies (`EnemyCatalog`), guardians (`GuardianSpec`) and upgrades work the same way.

Temporary variations use `with`, which copies an immutable record:

```csharp
Get(id) with { EnemyHealth = 0.8f, EnemyDamage = 0.65f }
```

## Compared with a business application

| Business application | This game |
|---|---|
| Waits for requests | Runs 60 times per second, with or without input |
| Database and repositories | Two small JSON files |
| Dependency injection container | About ten `new` lines in `ParasiteGame.LoadContent` |
| Domain events, often asynchronous | Synchronous events inside one step |

An entity component system (ECS) was not used. It pays off with thousands of objects; here
there are at most a few dozen.

Next: [2. The life of a frame and the simulation](../02-simulation/README.md)

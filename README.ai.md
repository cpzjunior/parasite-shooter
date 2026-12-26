# AI Index

Machine-oriented semantic index for retrieval agents.

## About the Project

Parasite Shooter: Microscopic Menace is a single-player top-down shooter written in C# with MonoGame (DesktopGL, .NET 10). It is a didactic game built with the skill create-didactic-monogame (https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame): code is fully documented and docs explain design decisions, not only usage.

It implements the concept from https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/parasite-shooter-microscopic-menace. The player is a parasite that crosses six organs (Bloodstream, Heart, Lungs, Intestines, Liver, Brain), infects target cells, defeats a guardian per organ, spends biomass on six upgrades, and can play an endless survival mode.

## Project Facts

* Build and run: `dotnet tool restore`, `dotnet run --project src/ParasiteShooter`. Tests: `dotnet test` (xUnit, `tests/ParasiteShooter.Tests`).
* `Directory.Build.props`: net10.0, nullable, no implicit usings, warnings as errors. The game project generates XML docs, so every public member needs `/// <summary>` (CS1591).
* Layer rule: `Core/` is pure C# (System.Numerics) and never references MonoGame; dependencies only point into Core.
* `Core/World.cs` simulates one run. `Core/Immunity/ImmuneSystem.cs` moves enemies. `Core/Directors/` holds `IDirector`: `InfectionDirector` (campaign) and `WaveDirector` (survival). `Core/Organs/` holds rules, map generation, currents and path finding. `Core/Evolution/` holds upgrades and the campaign save. `Core/Controllers/` holds `IParasiteController`, `AutoAim` and `AutoPilot` (simulations and tests only).
* Organs, enemies, guardians and upgrades are data: `OrganCatalog`, `EnemyCatalog`, `GuardianSpec`, `UpgradeKind` with `ParasiteStats.From`.
* Units: 1 world unit = 1 pixel of the 1280x720 virtual screen; tiles are 64 units; maps are 40x25 tiles. `Rendering/Camera.cs` is the only converter between world and screen.
* Randomness: map seed = campaign seed + organ index * 7919; each run has its own spawn seed; `World.Random` is the only source of chance in a run. `Random.Shared` appears only in seeds and decoration.
* Saves: `settings.json` and `campaign.json` in the folder chosen by `SaveFolder.Find` (application data, else home, else temporary with an on-screen warning); sanitized on load.
* Texts: `src/ParasiteShooter/Content/Lang/{en,pt-BR,es,it,de}.json`; tests enforce equal keys, equal placeholders, enum-derived keys and Latin-1 only.
* F2 saves a PNG and F3 records an MP4 (needs ffmpeg on the PATH) in Debug and Release builds. F9 wins a campaign run and F10 loses any run, Debug only. Touch: two floating sticks (`TouchController`); aiming is automatic while the right half has no finger; pause button at the top.
* Platforms: desktop (`src/ParasiteShooter`), browser (`src/ParasiteShooter.Web`) and Android (`src/ParasiteShooter.Android`) share the source files; differences are behind `Platform/IGamePlatform.cs`. The last two are not in the solution and need .NET workloads. With touch, menus draw a directional pad, a confirm and a back button (`Rendering/TouchLayout.cs`, `UI/Menu.cs`) and a tap only selects a row; a second tap activates it. `IGamePlatform.Quit` closes the game (Android asks first and ends its process, because MonoGame's `Exit` only sends it to the background).
* Media: eight in-game screenshots (PNG, 1280x720, F2, English UI) in `docs/media/images/`, shown in the README: infection, acid, guardian, survival-upgrade, menu, campaign, evolution, result. The combat scenes were played by `AutoPilot`.
* Videos: three silent gameplay recordings (MP4, H.264, 1280x720, 60 fps, F3) in `docs/media/videos/`, of the Bloodstream (145254), its guardian (145408) and the Heart (145446). Their covers are `docs/media/images/video-{bloodstream,guardian,heart}.png`, frames extracted from the videos.
* Releases: `scripts/publish.ps1` (PowerShell 7.4+) checks `<Version>` against `GameInfo.Version`, runs the tests and writes one self-contained package per runtime (Windows `.zip`, Linux and macOS `.tar.gz`, each x64 and ARM64) to `artifacts/release/<version>/`.
* Code comments are in English. Human docs exist in en and pt-BR; agent docs in `*.ai.md`.
* License: MIT. Contribution rules for agents: `CONTRIBUTING.ai.md`.

## Content Index

PSM-01 slug: architecture topics: layering, pure-core, event-bus, strategy, director, composition-root, data-driven-rules, camera, read-only-view thesis: rules live in a MonoGame-free Core that announces events; scenes, sounds and drawing only listen and look, which makes whole runs testable and simulatable.
source: docs/01-architecture/README.ai.md

PSM-02 slug: simulation topics: fixed-time-step, commands, exponential-smoothing, tile-collision, sub-steps, currents, flow-field, line-of-sight, enemy-behaviors, guardian-attacks thesis: one ordered 60 Hz step moves everything with step-independent formulas; crowds find the player with a single breadth-first search.
source: docs/02-simulation/README.ai.md

PSM-03 slug: how-to topics: add-organ, add-enemy, add-guardian, add-upgrade, add-text, add-language, add-sound, balance-simulation, screenshot, video, release thesis: common changes are recipes over a few known files, protected by tests.
source: docs/03-how-to/README.ai.md

PSM-04 slug: campaign topics: procedural-generation, cellular-automata, seeds, farthest-point-sampling, clean-path-guarantee, upgrades, economy, survival, balance-by-simulation, debug-mode thesis: every organ changes one rule and the numbers come from hundreds of simulated campaigns.
source: docs/04-campaign/README.ai.md

PSM-05 slug: audio topics: procedural-audio, oscillators, envelopes, menu-music, pentatonic, cooldown, stereo-pan thesis: all audio is synthesized at startup and comfort rules are enforced by tests.
source: docs/05-audio/README.ai.md

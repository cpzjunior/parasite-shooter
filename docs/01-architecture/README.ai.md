Parasite Shooter is one MonoGame DesktopGL project whose layers are folders and namespaces. `Core/` is pure C# with System.Numerics and never references MonoGame; dependencies only point into Core. This allows unit tests without a window, whole simulated campaigns (`AutoPilotTests`, balance runs) and rule changes without reading drawing code.

`Core/World.cs` simulates one run and implements the read-only `IWorldView` given to controllers and drawing. `Core/Immunity/ImmuneSystem.cs` decides enemy behavior by `EnemySpec.Behavior`. `Core/Directors/IDirector` separates modes: `InfectionDirector` spawns by time, sends the guardian after the last infected cell and finishes the run when it dies; `WaveDirector` spawns waves and sets `IsWaiting` while the player chooses one of three upgrades, which freezes `World.Update`. `World` contains no mode or organ checks.

Controllers implement `IParasiteController.GetCommand(IWorldView, float)` and return `ParasiteCommand(Move, Aim, Fire)`; `World` enforces speed and rate of fire. Implementations: `KeyboardMouseController`, `KeyboardController` (automatic aim and fire through `AutoAim`) and `GamePadController` in `Input/ParasiteControllers.cs`; `AutoPilot` in Core for tests and simulations.

`Core/Events` holds a synchronous `EventBus` and `GameEvents.cs`. Each run has its own bus. `Scenes/RunEffects.cs` subscribes in `PlayScene.Enter`, turns events into sounds, particles, camera shake and announcements, and is disposed in `Exit`. `PlayScene` controls flow (pause, upgrade choice, end); `RunSetup.Build` creates the `World` for a mode and organ; `RunHud`, `OrganDrawing` and `CellDrawing` draw.

`Rendering/Camera.cs` is the only converter between world units and screen pixels; it clamps to the map and ignores shake when converting the mouse. `ParasiteGame.LoadContent` is a hand-written composition root. `SceneManager` defers scene switches to the next update.

Rules are immutable records in catalogs (`OrganCatalog`, `EnemyCatalog`, `GuardianSpec`), varied with `with` (`OrganCatalog.ForSurvival`). ECS is not used because there are only dozens of objects.

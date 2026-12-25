Recipes and the files they touch.

New organ: `OrganId`, `OrganCatalog.All` (same order as the enum), `OrganPalette.Create`, keys `organ.{Id}`, `organ.{Id}.story|rule|science` and `guardian.{Guardian.Id}` in all five language files; `CampaignScene` row height fits six organs. New immune cell: `EnemyKind`, `EnemyCatalog`, optionally `EnemyBehavior` plus a method in `ImmuneSystem`, shape and color in `Rendering/CellDrawing.cs`, `OrganRules.Spawns`, `WaveDirector.Arrivals`, a test in `WorldTests`. New guardian: a `GuardianSpec`, plus color and body by `Id` in `CellDrawing.ColorOf(GuardianSpec)` and `CellDrawing.DrawGuardian` (default: red spiky amoeba); new attack: `GuardianAttack` plus `ImmuneSystem.StartAttack`. New upgrade: `UpgradeKind`, `ParasiteStats.From`, keys `upgrade.{Kind}` and `upgrade.{Kind}.help`; evolution and survival screens list it automatically.

New screen: derive from `Scene`, build a `Menu`, open with `Services.Scenes.Switch`. New text: every file in `src/ParasiteShooter/Content/Lang/`, Latin-1 only; use `Renderer.DrawFitted` for single lines and `Renderer.DrawWrapped` for paragraphs. New language: a JSON file plus `LanguageCatalog`. New option: `GameSettings` (with `Sanitize`), `GameServices`, `OptionsScene`. New sound: `SoundCue`, `AudioService` constructor, a handler in `RunEffects`.

Venom tuning: `VenomPerVolley`, `RechargeDelaySeconds`, `RecoveredVenom` in `Parasite`, `RechargeSeconds` in `ParasiteStats.Base`.

Difficulty: include `Core/**/*.cs` in a console project and play seeds with `AutoPilot` and `PilotProfile.Beginner|Average|Expert`; change one number at a time and compare with the table in chapter 4.

Capture: F2 writes a 1280x720 PNG to `Pictures/Parasite Shooter`; F3 toggles a silent H.264 60 fps MP4 in `Videos/Parasite Shooter` by piping raw RGBA frames to ffmpeg, which must be on the PATH. Missing special folders fall back to the home folder. Closing the window finishes the file; killing the process may corrupt it.

Release: keep `<Version>` in the csproj equal to `GameInfo.Version`, then run `scripts/publish.ps1` (PowerShell 7.4+, copied unchanged from the skill; `-Runtimes`, `-SkipTests`); one self-contained package per runtime (Windows `.zip`, Linux and macOS `.tar.gz`, each x64 and ARM64); tag `v<version>`.

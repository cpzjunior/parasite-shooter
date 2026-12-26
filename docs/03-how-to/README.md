| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. How-to recipes

Step-by-step guides for the most common changes, with the files each one touches.

## Add an organ

1. Add a value to `OrganId` (`Core/Organs/OrganId.cs`). The order is the campaign order.
2. Add its rules to `OrganCatalog.All`, in the same position.
3. Add its color to `OrganPalette.Create` in `Rendering/Themes.cs`.
4. Add `organ.{Id}`, `.story`, `.rule`, `.science` and `guardian.{Guardian.Id}` to every
   language file.
5. Run `dotnet test`: the tests check the order, the maps and the texts.
6. Simulate the difficulty ([below](#tune-the-difficulty)).

`MenuTop` and the row height in `CampaignScene` fit six organs; a seventh needs smaller rows.

## Add an immune cell

1. Add a value to `EnemyKind` and its numbers to `EnemyCatalog`. If an existing
   `EnemyBehavior` fits, the simulation is ready.
2. For a new behavior, add a value to `EnemyBehavior` and a method to `ImmuneSystem`.
3. Give it a color and a **shape** in `Rendering/CellDrawing.cs`. Color alone is not enough:
   many people cannot tell some colors apart.
4. Add it to the `Spawns` of some organ and to `Arrivals` in `WaveDirector`.
5. Write a test in `WorldTests` for what makes it special.

## Create a guardian

Guardians are one line of data:

```csharp
new GuardianSpec("DustCell", 130f, 70f, 2.5f,
    new[] { GuardianAttack.Dust, GuardianAttack.Fan, GuardianAttack.Summon }, Radius: 56f)
```

The values are identifier, health, speed, seconds between attacks, the attack list and the
size. For a new attack, add a value to `GuardianAttack` and a case to
`ImmuneSystem.StartAttack`.

For its own body, add its color to `CellDrawing.ColorOf(GuardianSpec)` and a case to
`CellDrawing.DrawGuardian`. Without them, it gets the red spiky amoeba.

## Add an upgrade

1. Add a value to `UpgradeKind`.
2. Apply it in `ParasiteStats.From`. If no existing number fits, add one to `ParasiteStats`
   and use it in `World`.
3. Add `upgrade.{Kind}` and `upgrade.{Kind}.help` to every language file.

The evolution screen and the survival choices show it automatically.

## Add a screen

1. Create a class in `Scenes/` that derives from `Scene`.
2. Build a `Menu` in the constructor and implement `Update` and `Draw`.
3. Open it with `Services.Scenes.Switch(new MyScene(Services))`.

`SurvivalScene` is a good small example.

## Add a text or a language

- **Text:** add the key to all five files in `Content/Lang/` and use `Text.Get("my.key")`, or
  `Text.Format` for `{0}` placeholders.
- **Language:** copy `en.json`, translate the values and register the language in
  `Localization/LanguageCatalog.cs`.

Only Latin-1 characters are in the fonts. Texts vary in length between languages: use
`Renderer.DrawFitted` for one line and `Renderer.DrawWrapped` for paragraphs.

## Add an option

1. Add the property to `Settings/GameSettings.cs` and check it in `Sanitize`.
2. Add a method to `Scenes/GameServices.cs` that changes, applies and saves it.
3. Add a row to `Scenes/OptionsScene.cs` and its text to the language files.

## Add a sound

1. Add a value to `SoundCue` and synthesize it in the `AudioService` constructor.
2. Play it from `Scenes/RunEffects.cs`, in the handler of the right event.

## Tune the difficulty

Do not tune by feeling alone. `Core/` does not need a window, so a small console program can
include its files and play hundreds of runs:

```csharp
var rules = OrganCatalog.Get(OrganId.Heart);
var world = new World(rules, OrganGenerator.Generate(rules, seed), genome,
    new InfectionDirector(), new EventBus(), seed);
var pilot = new AutoPilot(PilotProfile.Average, seed);
while (world.Phase == RunPhase.Playing)
{
    world.Update(1f / 60f, pilot.GetCommand(world, 1f / 60f));
}
```

The amount of shooting is another lever: `VenomPerVolley`, `RechargeDelaySeconds` and
`RecoveredVenom` in `Core/Parasite.cs`, and `RechargeSeconds` in `ParasiteStats.Base`.

Change **one** number, run the same seeds and compare. The reference results are in
[chapter 4](../04-campaign/README.md#balance-by-simulation).

## Capture screenshots and video

Both work in Debug and Release builds.

- **F2** saves a PNG to `Pictures/Parasite Shooter/`.
- **F3** starts and stops an MP4 recording (H.264, 60 fps) in `Videos/Parasite Shooter/`.

If the system has no such folders, they go to the home folder. Captures are always 1280x720,
without the black bars, whatever the window size. The red dot and the messages are drawn only
on the window and never appear in captures.

Recording needs [ffmpeg](https://ffmpeg.org) on the `PATH`. On Windows, run
`winget install Gyan.FFmpeg` and reopen the terminal and the IDE: until then they keep the
old `PATH`, and F3 says that ffmpeg is missing.

How it works (`Rendering/FrameCapture.cs`): the finished frame is still in the renderer's
`RenderTarget2D`. The recorder copies it with `GetData` and writes the raw pixels to the
input of an `ffmpeg` process. Things to know:

- The video is silent, because MonoGame does not expose the mixed audio. Use OBS Studio for a
  trailer with sound.
- If ffmpeg falls behind, the game waits. Frames are never dropped, but a slow machine plays
  slower while recording.
- Stop with F3 or by closing the window. The debugger's Stop button kills the process and can
  leave a broken file.

## Build the browser and Android versions

Both compile the same source files as the desktop game; each project only adds an entry point
and one platform class. They are not in the solution, because they need extra tools and the
desktop game does not.

### Browser

**Uses:** the project `src/ParasiteShooter.Web`, .NET compiled to WebAssembly, and a preview of
MonoGame, the first with web support.

**Install**, only once (`dotnet-serve` is a small web server for testing):

```bash
dotnet workload restore src/ParasiteShooter.Web/ParasiteShooter.Web.csproj
dotnet tool install -g dotnet-serve
```

**Build and test:**

```bash
dotnet publish src/ParasiteShooter.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Open `http://localhost:8080`. Opening `index.html` from the disk does not work. To publish, send
the content of `artifacts/web/wwwroot` to itch.io or GitHub Pages as it is. Saves stay in the
player's browser.

### Android

**Uses:** the project `src/ParasiteShooter.Android`, the stable MonoGame, the Android SDK and a JDK.
Visual Studio is not required.

**Install**, only once. The second command downloads the Android SDK and the JDK to `C:\android`
and accepts the Android licenses; the last two tell the build where they are. On Linux and macOS,
change the folders and set the two variables in your shell.

```powershell
dotnet workload install android
dotnet build src/ParasiteShooter.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Open a new terminal afterwards. If you use Visual Studio, its ".NET Multi-platform App UI
development" workload replaces this step.

**Build and test**, with a phone connected (USB debugging on) or an emulator open:

```bash
dotnet build src/ParasiteShooter.Android -t:Run
```

To get an `.apk` to copy to the phone, use `./scripts/publish.ps1 -Android`
([Publish a release](#publish-a-release)).

To support another system, implement `Platform/IGamePlatform.cs` in a new project like these.

## Publish a release

`scripts/publish.ps1` builds the packages players download. It runs on PowerShell 7.4+
(Windows, Linux or macOS):

1. Change the version in **two** places: `<Version>` in `ParasiteShooter.csproj` and
   `GameInfo.Version` (shown on the menu). The script stops if they disagree.
2. Run `./scripts/publish.ps1` from the repository root. It runs the tests, publishes a
   self-contained Release build per system (players do not need .NET) and packs each one into
   `artifacts/release/<version>/`.
3. Create the `v<version>` tag (for example `v1.1.0`) on GitHub and attach the packages to the release.

The default is every desktop system MonoGame supports: Windows, Linux and macOS, each for x64
and ARM64. Choose fewer with `-Runtimes win-x64, linux-x64`. Release builds do not include the
debug keys (F9/F10). Windows packages are `.zip`; Linux and macOS ones are `.tar.gz`, which
keeps the permission to run the game. The macOS build is not notarized by Apple, so on the
first launch the player has to allow it in the system's privacy and security settings.

The script comes from the skill and finds the project, the name and the version by itself.
`-Web` adds the browser version as a `.zip` and `-Android` adds an `.apk`, signed with the
debug key of the computer that builds it: a phone only updates the game if the new `.apk` has
the same key.

Previous: [2. The life of a frame and the simulation](../02-simulation/README.md) · Next: [4. Campaign design](../04-campaign/README.md)

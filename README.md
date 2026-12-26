| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Parasite Shooter: Microscopic Menace

A top-down shooter built with MonoGame (C#/.NET). You are a parasite. Travel through six
organs, infect their cells, survive the immune system and take over the host.

This is a **didactic game**, built with the skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
the code is fully documented, and the [documentation](#learn-from-the-code) explains how and
why it is built this way.

## Features

- **Six organs, six rules:** the bloodstream drifts, the heart pushes with every beat, the
  lungs inhale and exhale, the intestines hide acid, the liver slows you down with toxins
  and the brain combines them.
- **An immune system based on real biology:** neutrophils chase, antibodies stick to you,
  macrophages absorb punishment, T cells shoot and mast cells explode.
- **Six guardians:** each organ has a boss with its own body and its own signature attack.
- **Limited venom:** holding the trigger drains it, and running dry blocks your shots for a
  moment. Choosing when to shoot matters.
- **Evolution:** collect biomass and spend it on six upgrades with three levels each.
- **Survival:** endless waves, one upgrade after each wave, a guardian every five waves and
  a record to beat.
- **Generated maps:** every campaign has its own organs, rebuilt from a single number.
- **Options:** 5 languages (English, Português, Español, Italiano, Deutsch); master, music
  and effects volumes; keyboard and mouse, keyboard only (automatic aim) or gamepad;
  fullscreen; 4 color themes; parasite color; and a switch for screen shake.
- **No image or sound files:** the art is made of circles and lines, and all audio is
  synthesized in code.

## Screenshots

<table>
<tr>
<td align="center"><img src="docs/media/images/infection.png" alt="Infecting a cell in the intestines"><br><sub>Infecting a cell in the intestines</sub></td>
<td align="center"><img src="docs/media/images/acid.png" alt="Mast cells between acid pools"><br><sub>Mast cells between acid pools</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/guardian.png" alt="The guardian of the intestines"><br><sub>The guardian of the intestines</sub></td>
<td align="center"><img src="docs/media/images/survival-upgrade.png" alt="Survival: choosing an upgrade"><br><sub>Survival: choosing an upgrade</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/menu.png" alt="Main menu"><br><sub>Main menu</sub></td>
<td align="center"><img src="docs/media/images/campaign.png" alt="Campaign"><br><sub>Campaign</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/evolution.png" alt="Evolution"><br><sub>Evolution</sub></td>
<td align="center"><img src="docs/media/images/result.png" alt="Result"><br><sub>Result</sub></td>
</tr>
</table>

## Videos

> **Note:** the videos have no sound. MonoGame does not expose the mixed audio, so the game's recorder (F3) captures only the picture.

Click an image to open the video.

<table>
<tr>
<td align="center"><a href="docs/media/videos/video-20261224-145254.mp4"><img src="docs/media/images/video-bloodstream.png" alt="Bloodstream: the first infections"></a><br><sub>▶ Bloodstream: the first infections</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-145408.mp4"><img src="docs/media/images/video-guardian.png" alt="The fight against the Giant Neutrophil"></a><br><sub>▶ The fight against the Giant Neutrophil</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-145446.mp4"><img src="docs/media/images/video-heart.png" alt="Heart: macrophages, antibodies and running out of venom"></a><br><sub>▶ Heart: macrophages, antibodies and running out of venom</sub></td>
</tr>
</table>

## Requirements

The desktop game only needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). The other
versions are optional:

| Version | Project | MonoGame | Install besides .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/ParasiteShooter` | DesktopGL 3.8.6.1 | Nothing |
| Browser | `src/ParasiteShooter.Web` | WebGL2 3.8.7-preview.1 (a preview) | `wasm-tools` workload |
| Android 9 or newer | `src/ParasiteShooter.Android` | Android 3.8.6.1 | `android` workload, Android SDK and a JDK |

The commands are in [Build the browser and Android versions](docs/03-how-to/README.md#build-the-browser-and-android-versions).

## Run

```bash
dotnet tool restore
dotnet run --project src/ParasiteShooter
dotnet test
```

## How to play

| | Keyboard + mouse | Keyboard only | Gamepad | Touch |
|---|---|---|---|---|
| Move | WASD or arrows | WASD or arrows | Left stick | Left thumb, anywhere on the left half |
| Aim | Mouse | Automatic | Right stick | Automatic, or the right thumb on the right half |
| Shoot | Left button or Space | Automatic | Push the right stick | Automatic, or while the right thumb pushes |
| Menus | Arrows, Enter, Esc or mouse | Arrows, Enter, Esc | D-pad, A, B | Buttons on the screen, or two taps on the row |
| Pause | Esc or P | Esc or P | Start | Button at the top |

| Key | Action |
|---|---|
| F2 | Save a screenshot |
| F3 | Start or stop recording a video (needs ffmpeg) |
| F11 or Alt+Enter | Fullscreen |

1. Find the marked cells; the map in the corner shows them.
2. Stay inside the ring until the cell is infected. Progress is never lost, so retreat when
   you need to. An infected cell also heals you.
3. When every cell is infected, the guardian comes. Defeat it to conquer the organ.
4. Watch the purple bar. It holds 20 volleys and refills when you stop shooting; if it runs
   dry, you cannot shoot until 30% is back. In keyboard-only mode this rhythm is automatic.
5. Spend the biomass on **Evolve**. After a defeat you keep half of what you collected.

In Debug builds, **F9** wins the current campaign run and **F10** loses any run
([details](docs/04-campaign/README.md#debug-mode)).

## Learn from the code

| Chapter | What you will learn |
|---|---|
| [1. Architecture](docs/01-architecture/README.md) | Layers, the "Core doesn't know MonoGame" rule, events, patterns |
| [2. The life of a frame and the simulation](docs/02-simulation/README.md) | Game loop, movement, collisions, path finding, enemy behaviors |
| [3. How-to recipes](docs/03-how-to/README.md) | Add an organ, an enemy, an upgrade, a text, a sound; capture and release |
| [4. Campaign design](docs/04-campaign/README.md) | Generated maps, organs as data, evolution, balance by simulation |
| [5. Audio](docs/05-audio/README.md) | How sounds and music are synthesized without files |

Rules enforced by the build: warnings are errors, no implicit usings, nullable reference
types and **mandatory XML documentation** for every public member.

## Release

`scripts/publish.ps1` runs the tests and builds a self-contained package per system in
`artifacts/release/<version>/` ([details](docs/03-how-to/README.md#publish-a-release)).

## Contributing and license

Contributions are welcome: see [CONTRIBUTING](CONTRIBUTING.md). The code is under the
[MIT License](LICENSE).

## Credits

Original concept:
[Parasite Shooter: Microscopic Menace](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/parasite-shooter-microscopic-menace),
from the [project-ideas](https://github.com/cpzjunior/project-ideas) repository.

Fonts: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) and Anonymous Pro
(Mark Simonson), both under the SIL Open Font License (see `src/ParasiteShooter/Content/Fonts`).
Music and sound effects: original, generated by the game's code.

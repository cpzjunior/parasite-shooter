| 🇺🇸 [en](CONTRIBUTING.md) | 🇧🇷 [pt-BR](CONTRIBUTING.pt-BR.md) | 🤖 [ai](CONTRIBUTING.ai.md) |
|---|---|---|

# Contributing

Contributions to Parasite Shooter are welcome.

This is a didactic game, so the code is meant to be read as much as played. Contributions may
include bug fixes, gameplay ideas, balance adjustments, translations, documentation
improvements and clearer code.

## Issues

Use issues to report bugs, propose ideas or discuss significant changes. For a bug, provide
when possible:

* Game version (shown on the main menu) and operating system
* Control scheme
* Steps to reproduce, what happened and what you expected

## Pull Requests

Keep pull requests focused and explain what was changed and why. For significant changes (new
modes, new organs, architecture changes), open an issue first.

Before opening a pull request:

* Run `dotnet build` and `dotnet test`. Warnings are errors, so the build must be clean.
* Play the change at least once: tests do not show whether something is fun.

## Code Guidelines

* Keep `Core/` free of MonoGame.
* Communicate through events (`EventBus`) instead of direct calls between systems.
* Prefer data in the catalogs to new conditions in the simulation.
* Document every public member with `/// <summary>`; the build fails without it.
* Write every `using` explicitly.
* Add or update tests for changes in `Core/`.
* Write code comments in English and explain why, not only what.
* Back balance changes with a simulation (see
  [How-to recipes](docs/03-how-to/README.md#tune-the-difficulty)).

## Translations

* A new text needs its key in every file in `src/ParasiteShooter/Content/Lang/`.
* Use Latin-1 characters only and keep texts short.
* Documentation exists in English and Brazilian Portuguese, plus a version for AI agents. If
  you cannot update all of them, change the English one and say so in the pull request.

## Assets

Art is made of primitive shapes, and all audio is synthesized by code. Do not add images,
sounds, music or fonts you do not have the right to share.

## License

By contributing, you agree that your contributions may be distributed under the project's
[MIT License](LICENSE).

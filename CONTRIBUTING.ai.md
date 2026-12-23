Contribute only changes that improve the gameplay, correctness, clarity, accessibility or didactic value of Parasite Shooter. Preserve its purpose: a small, fully documented MonoGame shooter that people learn from.

When editing:

* Keep `Core/` free of MonoGame references; communicate between systems through `EventBus` events.
* Prefer catalog data (`OrganCatalog`, `EnemyCatalog`, `GuardianSpec`, `UpgradeKind`) to conditions in `World` or `ImmuneSystem`.
* Use `World.Random` for every random choice inside a run; determinism is tested.
* Document every public member with `/// <summary>` (CS1591 is an error), write every `using` explicitly and keep the build free of warnings.
* Run `dotnet build` and `dotnet test`; add or update tests for changes in `Core/`.
* Write code comments in English that explain why, not only what.
* Add every text key to all five files in `src/ParasiteShooter/Content/Lang/` with the same placeholders and Latin-1 characters only.
* Keep `.md`, `.pt-BR.md` and `.ai.md` in sync; if a translation is not possible, update English and state it in the pull request.
* Back balance changes with `AutoPilot` simulations and update the table in `docs/04-campaign`.
* Add no images, sounds, music or fonts without redistribution rights.
* Keep `<Version>` in the csproj and `GameInfo.Version` equal.

For significant changes, open an issue first. Contributions are distributed under the MIT License. The maintainer has final editorial authority.

# AGENTS.md — Rubaska

Guidelines for AI agents working in this repository.

## Project overview

- **Framework**: MonoGame 3.8.6.1 (DesktopGL)
- **Language**: C#, .NET 10
- **Solution layout**:
  - `Rubaska.Core/` — shared game logic library; owns the content pipeline (`Content/Rubaska.mgcb`)
  - `Rubaska.DesktopGL/` — executable entry point; references `Rubaska.Core`

## Build, run, test

- Build: `dotnet build`
- Run: `dotnet run --project Rubaska.DesktopGL`
- Always verify the project builds after making code changes, before reporting completion.
- If a build fails, fix the errors you introduced; do not work around them by disabling warnings or commenting out code unless asked.

## Coding conventions

- `PascalCase` for public members, types, and methods
- `_camelCase` for private fields; `camelCase` for locals and parameters
- Follow the style of the surrounding code — when in doubt, match the existing file
- Keep MonoGame lifecycle patterns intact (`Initialize` / `LoadContent` / `Update` / `Draw` / `UnloadContent`)
- Game loop timing goes through `GameTime`; do not introduce `Thread.Sleep`, `Task.Run`-based game logic, or wall-clock timers for per-frame behavior

## Content pipeline

- Assets live in `Rubaska.Core/Content/` and are built via `Rubaska.mgcb`
- Do not hand-edit generated content build outputs; add new assets through the `.mgcb` file
- Never commit or modify binary build artifacts under `bin/` and `obj/`
- Balance configs (player/enemy/weapon/character/mission parameters and the upgrade pool) are plain JSON in `Rubaska.Core/Config/` (`player.json`, `enemies/<type>.json`, `weapons/<type>.json`, `characters/<type>.json`, `missions/<id>.json`, `upgrades.json`), copied to output via the csproj, not through `.mgcb`; loaded by `GameConfig` at startup and reloaded in-game with R
- Play flow: main menu → `CharacterSelectScreen` (characters from `Config/characters/`) → `MissionSelectScreen` (missions from `Config/missions/`, currently display-only placeholders) → `GameplayScreen(characterType, missionId)`

## Scope and safety

- Read the files you are about to change before editing them
- Make the minimal change that solves the request; do not refactor unrelated code without asking
- Do not run `git commit`, `git push`, `git reset`, or any history-modifying command unless explicitly asked
- Do not create documentation files (`*.md` write-ups, summaries, READMEs) unless requested
- Do not add new NuGet packages or dependencies without asking first

## Agent behavior

- Work directly in the repo; do not use subagents
- Ask before performing anything destructive (deleting files, dropping features, reverting code)
- If a request is ambiguous in a way that changes the implementation approach, ask — otherwise proceed

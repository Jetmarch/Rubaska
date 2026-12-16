# AGENTS.md — Rubaska

Guidelines for AI agents working in this repository.

## Project overview

- MonoGame 3.8.6.1 (DesktopGL), C#, .NET 10
- `Rubaska.Core/` — shared game logic library; owns the content pipeline (`Content/Rubaska.mgcb`)
- `Rubaska.DesktopGL/` — executable entry point; references `Rubaska.Core`

## Build, run, test

- Build: `dotnet build`; run: `dotnet run --project Rubaska.DesktopGL`
- Always verify the build after code changes; fix introduced errors — do not disable warnings or comment out code unless asked

## Coding conventions

- `PascalCase` public members/types, `_camelCase` private fields, `camelCase` locals/parameters; match the surrounding file
- SOLID: one responsibility per class; new behaviors via composition or new implementations of existing abstractions, not new branches in unrelated classes; depend on small, cohesive interfaces
- Keep the MonoGame lifecycle (`Initialize`/`LoadContent`/`Update`/`Draw`/`UnloadContent`); per-frame timing goes through `GameTime` — no `Thread.Sleep`, `Task.Run` game logic, or wall-clock timers

## Content pipeline

- Assets live in `Rubaska.Core/Content/` and are built via `Rubaska.mgcb` (profile `HiDef`, required by the scene shader `Effects/Arena3D.fx`); never hand-edit build outputs or commit `bin/`/`obj/`
- Balance data (player/enemy/weapon/character/mission/effects/upgrades/shapes/render/audio) is plain JSON under `Rubaska.Core/Config/`, copied to output via the csproj (not `.mgcb`), loaded by `GameConfig` and reloaded in-game with R
- Play flow: main menu → character select → mission select → gameplay; the selected mission's spawn timeline drives the arena spawner (interval phases + one-shot events raising `SpawnRequest` batches on the `EventBus`; `statMultipliers` are applied on cached per-(type, multipliers) `EnemyConfig` copies so shared type configs are never mutated; missions without a `spawner` section use the legacy constant-based spawner)

## Core architecture

- `ArenaScene` owns a run (player, weapons, enemies, upgrades, XP, projectiles, combat effects, audio, 2.5D renderers); `GameplayScreen` creates it and reacts to gameplay events. Update order is significant: player → spawner → grid → flow field → enemies → item → weapons → enemy projectiles → orbs → combat effects → clamps → obstacle collisions → body collisions → camera last
- Player death stops world simulation/drawing immediately; the player plays `Die` on a black background and a game-over `MessageBoxScreen` (`darkenBackground: false`) opens once the clip finishes
- Debug hotkeys: R reloads JSON configs in place (values are copied into live instances; the spawn timeline reconfigures without resetting mission time), L toggles the debug overlay, F1 opens the debug menu
- Registries: enemy behaviors, weapons, items, hit/death effects and upgrade effects are discovered by reflection and matched by string keys to JSON fields; unknown keys fall back or are skipped with a console message. New content = new JSON + new implementation, no edits to dispatchers
- Enemy = stateful movement behavior + attack behavior created per spawn; behavior params live in a JSON section named after the behavior key, captured via `[JsonExtensionData]`
- `WorldGrid` is the broad-phase (walkability + per-cell enemy buckets, rebuilt every frame); `FlowField` is a Dijkstra field flooded from the player's cell, rebuilt only when the player changes cell; enemies steer by it
- `EventBus` is a static typed queue flushed once per frame after `base.Update` in `RubaskaGame.Update`; notifications only — damage, pickups and other mutations stay direct method calls; payloads must be data snapshots with no references to pooled objects (enemies, projectiles)
- `ObjectPool<T>` never resets items — callers initialize right after `Get()`

## 2.5D rendering

- Gameplay is 2D on the ground plane (`Vector2` → world `(X, 0, Z)`); `Rubaska.Core/Rendering/` owns the visual-only 3D layer (fixed yaw/pitch orthographic camera); the arena draws into its own letterboxed 3D viewport, HUD/menus stay 2D on top
- `SceneMeshRenderer` draws opaque ground/walls/obstacles with depth writes; `BillboardRenderer` batches units/sprites/beams/ground decals into a few draw calls; the player character is a 3D model baked at load into a sprite atlas; `ArenaLighting` feeds `Effects/Arena3D.fx`
- Mission `"obstacles"` are static boxes: they mark the walkability grid and push collision bodies out

## Combat

- Weapon/item behavior, targeting, damage type and effect fields in their JSON configs select implementations; one manually aimed active weapon slot (granting another replaces it) plus passive weapons; immutable `DamageInfo` is passed to `Enemy.TakeDamage`
- Status effects are composed per enemy: fire (stacking DoT), ice (slow per stack, stun at max), electricity (instant chain lightning that does not re-chain)
- One item slot: active items (shield — cone block + knockback push while held) or passive (med capsule — one-shot death prevention); equipping replaces
- Dash is built-in: fixed-distance burst, invulnerability, suppresses active-weapon attacks; balance in `player.json`, overridable per character
- Mass collisions: circles derived from `BoundingRectangle`; the heavier body pushes the lighter one (ties → player); a body pinned against the world border transfers the push back
- Time slowdown scales arena `GameTime` only (menus/HUD stay real-time); duration is in real seconds; non-lethal player damage triggers it, `PlayerDied` resets it

## Progression

- Kills drop magnet-pulling XP orbs; `PlayerLeveledUp` queues weighted level-up card picks
- `UpgradeConstants.UseUpgradeBoard` is currently `false` — picked upgrades apply immediately (the polyomino placement board is dormant code)
- `UpgradeManager` holds per-run state (stacks, enemy multipliers, world size, stats); unknown effect keys are skipped, so a bad `upgrades.json` entry cannot break a run

## Audio (LibPd)

- `IAudioService` (LibPDBinding) supports offline-baked one-shot patches and real-time streaming of `Audio/Patches/Main.pd` through a dedicated OpenAL context; `PlayCue` falls back baked → legacy `Content/Sounds` → silence; `.pd` files are optional
- `Main.pd` hosts 32 byte-identical (except index) `switch~`-gated voices; keep them identical when editing (edit one, regenerate the rest); `duration <= 0` marks a continuous loop stopped via `ISynthVoice.Stop`
- Never dispose `Pd` instances (LibPDBinding 0.15.0 multi-instance free is unsafe); the libpd print-hook delegate must stay rooted in a `static readonly` field, otherwise a GC collects it and the next libpd print crashes the process

## Platform and UI

- `RubaskaGame.IsMobile`/`IsDesktop` drive platform branches; settings (fullscreen, language, leaderboard) persist via `SettingsManager<T>`; UI strings come from .resx satellites
- Rendering targets a fixed 800×480 base resolution letterboxed into the backbuffer; `ScreenManager` keeps a screen stack, popup screens darken what is below; screen changes call `InputState.ResetInput()` so held attacks cannot leak across screens; `InputState` unifies keyboard/gamepad/mouse/touch

## Scope and safety

- Read files before changing them; make the minimal change; do not refactor unrelated code without asking
- No `git commit`/`push`/history-modifying commands unless asked; no new NuGet dependencies without asking; no new documentation files unless requested

## Agent behavior

- Work directly in the repo; no subagents
- Ask before destructive actions (deleting files, dropping features, reverting code); ask if a request is ambiguous in a way that changes the approach — otherwise proceed

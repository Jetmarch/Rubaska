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
- Balance configs (player/enemy/weapon/character/mission parameters, the upgrade pool and the shape pool) are plain JSON in `Rubaska.Core/Config/` (`player.json`, `enemies/<type>.json`, `weapons/<type>.json`, `characters/<type>.json`, `missions/<id>.json`, `upgrades.json`, `shapes.json`), copied to output via the csproj, not through `.mgcb`; loaded by `GameConfig` at startup and reloaded in-game with R
- Play flow: main menu → `CharacterSelectScreen` (characters from `Config/characters/`) → `MissionSelectScreen` (missions from `Config/missions/`) → `GameplayScreen(characterType, missionId)`; the selected mission's spawn timeline drives the arena spawner

## Spawn timeline

- Each mission's `Config/missions/<id>.json` carries an optional `"spawner"` section: interval `phases` (enemy type, `from`/`to`/`interval`/`batchSize` in mission seconds, optional `ringRadius`) plus one-shot `events` (`time`, `count`); enemies spawn on a ring around the player clamped to the world, unknown types fall back to the default enemy
- `SpawnTimeline` (`Game/SpawnTimeline.cs`) tracks mission time and raises `SpawnRequest` batches on the `EventBus`; `ArenaScene` places the batches and enforces `ArenaConstants.MaxEnemies`. Missions without a `spawner` section fall back to the legacy constant-based spawner (weighted-random type every `EnemySpawnInterval`)
- Config reload (R) re-`Configure`s the timeline in place: elapsed time is kept, ended phases and passed events do not replay; invalid entries are skipped with a console message

## Enemy behaviors

- `Enemy` composes a movement behavior and an attack behavior; both live in `Rubaska.Core/Game/Enemies/` (namespace `Rubaska.Core.Enemies`)
- Behaviors are discovered by `EnemyBehaviorRegistry` via reflection (same pattern as upgrade effects) and matched by string key to the `"movement"` / `"attack"` fields of `enemies/<type>.json`; unknown keys fall back to `walk` / `contact`
- Built-in movement keys: `walk`, `jump` (slime hops), `teleport` (blink on a cooldown, damage resets it), `charge` (accelerate → locked-heading rush → recover cycle)
- Built-in attack keys: `contact` (melee cone), `projectile` (contact + fires `EnemyProjectile` at the player); ranged attacks extend `ContactAttack`, so every enemy keeps contact damage
- Behavior parameters go into a JSON section named after the behavior key (e.g. `"jump": { "jumpSpeed": 420, ... }`); sections are captured via `[JsonExtensionData]` on `EnemyConfig` and deserialized by the behavior itself through `EnemyConfig.GetBehaviorParams<T>()`, so new behaviors add new sections without touching `EnemyConfig`
- Unlike upgrade effects (stateless, shared), behavior instances are stateful and created per enemy spawn
- The arena spawner picks enemy types by weighted random using `"spawnWeight"` (default 1) from each type's config; enemy projectiles are owned by `EnemyProjectileManager` in `ArenaScene`

## Gameplay scene

- `ArenaScene` (`Rubaska.Core/Scene/`) owns everything in a run: `Player`, `WeaponSystem`, `UpgradeManager`, `UpgradeBoard`, the enemy list and its pool, `WorldGrid`/`FlowField`, `ExperienceSystem`, `EnemyProjectileManager`, `Camera2D` and `ArenaDebugOverlay`; `GameplayScreen` creates it and reacts to gameplay events on the `EventBus` (player death → game-over `MessageBoxScreen`, level-up → `LevelUpScreen`)
- Update order is significant: player → spawner → `grid.Rebuild` → `flowField.Update` → enemies (each gets neighbors and a flow direction via `EnemyContext`) → weapons → enemy projectiles → orbs → position clamps → camera (always last)
- The arena spawner is driven by the mission spawn timeline (see above); world size lives in `ArenaConstants` (world defaults to 4000×4000 and can be resized by upgrades)
- Arena debug hotkeys: R reloads the JSON configs in place (values are copied into existing instances, so live objects pick changes up; the spawn timeline is reconfigured without resetting mission time), L toggles `ArenaDebugOverlay` (flow-field arrows, blocked/unreachable cells, enemy headings and attack cones, and a Gantt-style spawn timeline strip: phase lanes with type labels, next-batch ticks, one-shot event markers, axis and a "now" cursor)

## Event bus

- Gameplay notifications go through the static typed `EventBus` (`Game/EventBus.cs`): producers call `EventBus.Raise(new SomeEvent(...))` from anywhere, consumers `EventBus.Subscribe<SomeEvent>(handler)` / `Unsubscribe<SomeEvent>(handler)`
- Events are queued and dispatched once per frame: `RubaskaGame.Update` calls `EventBus.Flush()` after `base.Update`, so the moment an event happens is decoupled from its handling; events raised by handlers during a flush are deferred to the next frame, and events with no subscribers are dropped on raise
- Event payloads live in `Game/GameEvents.cs` (`EnemyKilled`, `PlayerDamaged`, `PlayerDied`, `PlayerLeveledUp`, `WorldSizeChanged`); `SpawnRequest` (`Game/SpawnTimeline.cs`) doubles as the spawn payload
- Current wiring: `ArenaScene` subscribes in `LoadContent` to `EnemyKilled` (drops XP orbs), `PlayerDamaged` (camera shake), `SpawnRequest` (places enemy batches) and `WorldSizeChanged` (rebuilds grid, flow field and camera bounds), removing them in `Unload()`; `GameplayScreen` subscribes to `PlayerDied` (game over) and `PlayerLeveledUp` (level-up queue) and unsubscribes in `UnloadContent`
- Bus rules: notifications only — damage application, pickups and other state mutations stay direct method calls (contact/projectile hits, orb pickup → `Player.AddExperience`); payloads are data snapshots and must never keep references to pooled objects (enemies, projectiles)

## Pathfinding and spatial queries

- `WorldGrid` — fixed-cell grid over the world: walkable flags plus per-cell enemy buckets rebuilt every frame; `GetEnemiesNear(position, radius, results)` is the broad-phase for weapons, enemy separation and contact checks
- `FlowField` — Dijkstra integration field flooded from the player's cell (cardinal cost 10, diagonal 14, no corner cutting); rebuilt only when the player changes cell; enemies steer with `GetDirection(position)`
- When a worldSize upgrade fires `WorldSizeChanged` on the `EventBus`, `ArenaScene` rebuilds the grid, flow field and camera bounds from scratch

## Weapons

- `WeaponSystem` owns the player's weapons plus pooled player projectiles (`PlayerProjectile`) and damage zones, and resolves hits (grid broad-phase, then circle-vs-bounds via `Enemy.IntersectsCircle`)
- The concrete class is picked by `"behavior"` in `weapons/<type>.json` through `WeaponFactory`: `projectile`, `aura`, `groundZone`, `orbital`; unknown keys fall back to `projectile`
- `"targeting"` modes for projectile/groundZone: `nearest`, `random`, `randomDirection`, `playerDirection`, `playerPosition`
- Base `Weapon` is a cooldown timer calling `Fire`; persistent weapons (aura, orbitals) override `Update` entirely. Each weapon instance carries `WeaponStats` for per-weapon upgrade modifiers; global modifiers live in `Player.Stats` (`PlayerStats`, additive multipliers starting at 1)
- Drawing is split: `DrawUnder` (zones/auras, below enemies) and `DrawOver` (orbitals/projectiles, above the player)

## Experience, leveling, and upgrades

- Killed enemies drop pooled orbs (`ExperienceSystem`) that magnet-pull to the player (`experience.json`: `pickupRadius`/`pickupSpeed`); the xp curve is `baseXpToLevel + xpPerLevel * (level - 1)`
- A `PlayerLeveledUp` event queues one `LevelUpScreen` per pending level: the game pauses, `UpgradeManager.GetOffers` deals `cardCount` distinct weighted picks and rolls a shape from the `Config/shapes.json` pool for each card (`UpgradeOffer`; empty pool falls back to a single cell), and a card is chosen with keys 1–N or a click
- Picking a card opens `ShapePlacementScreen`: the card's shape (`UpgradeShape` — polyomino rows of `X`/`.` text with precomputed rotations) must be placed on the run's `UpgradeBoard` (10×10, lives in `ArenaScene`); left click places, R / right click rotates, Esc skips and the upgrade is lost — the effect applies only after a successful placement, and placed cells are tinted by the upgrade's target color (shared `UpgradeTargetColors` palette)
- `UpgradeManager` holds per-run state: stack counts (stacking has no limit), enemy speed/damage multipliers, the world-size multiplier, and player/weapon stats written through effect handlers
- Effect handlers are `IUpgradeEffect` implementations discovered by `UpgradeEffectsRegistry` via lazy reflection (plugins can add assemblies through `RegisterAssembly`; a later registration overrides the same key). Built-in keys: player (`moveSpeed`, `maxHealth`), global weapon (`damage`, `cooldown`, `area`), projectile (`projectileCount`, `projectileSpeed`), per-weapon (`weaponDamage`, `weaponCooldown`, `weaponArea`, `weaponProjectiles`, `weaponPierce`, `weaponOrbitals`, `weaponDuration` — offered only while the player owns the `"weapon"` from the upgrade entry), enemy (`enemySpeed`, `enemyDamage`), arena (`worldSize`), and `grantWeapon`
- An upgrade whose effect key has no handler is skipped with a console message, so a bad `upgrades.json` entry cannot break a run

## Camera, HUD, and shared helpers

- `Camera2D`: lerped follow with velocity lookahead (`CameraConstants.LookaheadTime`), clamped to world bounds, decaying shake impulses; the camera shakes by subscribing to `PlayerDamaged` on the `EventBus`
- `Hud` draws the health bar, XP bar and empty ability slots from `HudConstants` using the shared `Sprites/blank` texture
- `ObjectPool<T>`: stack-based, optionally prewarmed, not thread-safe; used for enemies, projectiles, damage zones and orbs. The pool never resets items — callers initialize right after `Get()` (usually via `Reset`)
- `PlayerProjectile` (Weapons) and `EnemyProjectile` (Enemies) share the abstract `Projectile` base (`Game/Projectile.cs`): movement, lifetime and drawing live there, faction hit logic stays in the derived classes, and each faction keeps its own pool and collision path. Circle-vs-rectangle tests go through the shared `Collision2D` helper (`Enemy.IntersectsCircle`, both projectile factions)
- `Animation`/`AnimationPlayer` drive flipbook sprite strips (Idle/Run/Die per sprite folder); player and enemies derive their `BoundingRectangle` from the frame size

## Screens and input

- `ScreenManager` (a `DrawableGameComponent`) keeps a stack of `GameScreen`s: only the topmost uncovered screen gets `HandleInput`; `IsPopup` screens darken what is below instead of hiding it; transitions use `ScreenState` plus `TransitionOnTime`/`TransitionOffTime`
- Rendering targets a fixed 800×480 base resolution; `ScalePresentationArea` letterboxes it into the real backbuffer via `GlobalTransformation`, and `InputState` receives the inverted matrix so mouse/touch map back to game coordinates
- Menu screens build on `MenuScreen`/`MenuEntry`; `MessageBoxScreen` is the generic confirm popup (also used for game over)
- `InputState` unifies keyboard, gamepad, mouse and touch for up to 4 players and exposes high-level queries (`IsMenuSelect/Up/Down`, `IsPauseGame`, `IsUIClicked`, new-press helpers) plus a virtual cursor moved by stick/arrows
- `VirtualGamePad` (on-screen touch controls) exists in `Inputs/` but is not currently wired into any screen

## Settings, localization, and particles

- `RubaskaGame.IsMobile`/`IsDesktop` static flags drive platform branches: settings storage, fullscreen, mouse visibility, backbuffer size (desktop defaults to 1280×768 windowed)
- `SettingsManager<T>` wraps an `ISettingsStorage` (Desktop/Mobile/Console implementations); two instances are registered as game services: `RubaskaSettings` (fullscreen, language index, menu particle effect) and `RubaskaLeaderboard`; `SettingsScreen` saves on every `PropertyChanged`
- Localization uses .resx satellite assemblies (`Localization/Resources.*.resx`); `LocalizationManager` discovers supported cultures from the satellites and sets the thread culture at startup from the saved language index; UI strings come from the generated `Resources` class
- `ParticleManager` is a game service with built-in effects (`Confetti`, `Explosions`, `Fireworks`, `Sparkles`); currently used by menu/settings screens, not gameplay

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

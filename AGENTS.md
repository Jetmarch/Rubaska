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
- Follow SOLID principles: keep each class focused on one responsibility (SRP); add new behaviors via composition or new implementations of existing abstractions rather than growing switch/if chains in unrelated classes (OCP); depend on small, cohesive interfaces rather than concrete god-objects (DIP/ISP); keep implementations substitutable for their base types (LSP)
- Keep MonoGame lifecycle patterns intact (`Initialize` / `LoadContent` / `Update` / `Draw` / `UnloadContent`)
- Game loop timing goes through `GameTime`; do not introduce `Thread.Sleep`, `Task.Run`-based game logic, or wall-clock timers for per-frame behavior

## Content pipeline

- Assets live in `Rubaska.Core/Content/` and are built via `Rubaska.mgcb` (profile `HiDef`, required by the 2.5D scene shader `Effects/Arena3D.fx`: `LitMesh`, `Billboard`, `GroundDecal` techniques)
- Do not hand-edit generated content build outputs; add new assets through the `.mgcb` file
- Never commit or modify binary build artifacts under `bin/` and `obj/`
- Balance configs (player/enemy/weapon/character/mission parameters, combat effects, the upgrade pool, the shape pool and the 2.5D visual settings) are plain JSON in `Rubaska.Core/Config/` (`player.json`, `enemies/<type>.json`, `weapons/<type>.json`, `characters/<type>.json`, `missions/<id>.json`, `effects/status/<id>.json`, `effects/hit/<key>.json`, `effects/death/<key>.json`, `upgrades.json`, `shapes.json`, `render.json`, `audio.json`), copied to output via the csproj, not through `.mgcb`; loaded by `GameConfig` at startup and reloaded in-game with R
- Play flow: main menu → `CharacterSelectScreen` (characters from `Config/characters/`) → `MissionSelectScreen` (missions from `Config/missions/`) → `GameplayScreen(characterType, missionId)`; the selected mission's spawn timeline drives the arena spawner

## Spawn timeline

- Each mission's `Config/missions/<id>.json` carries an optional `"spawner"` section: interval `phases` (enemy type, `from`/`to`/`interval`/`batchSize` in mission seconds, optional `ringRadius`, optional `statMultipliers`) plus one-shot `events` (`time`, `count`, optional `ringRadius`/`statMultipliers`); enemies spawn on a ring around the player clamped to the world, unknown types fall back to the default enemy. `statMultipliers` (`Config/EnemyStatMultipliers.cs`) multiplies base `EnemyConfig` numeric stats (`maxHealth`, `speed`, `turnSpeedDegrees`, `attackConeHalfAngleDegrees`, `contactDamage`, `damageInterval`, `separationRadius`, `separationSpeed`, `mass`, `hitFlashTime`, `xpReward`; omitted = 1) on a cached per-(type, multipliers) `EnemyConfig` copy in `ArenaScene`, stacking multiplicatively with `enemySpeed`/`enemyDamage` upgrades and refreshing on R without mutating the shared type config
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

- `ArenaScene` (`Rubaska.Core/Scene/`) owns everything in a run: `Player`, `WeaponSystem`, `UpgradeManager`, `UpgradeBoard`, the enemy list and its pool, `WorldGrid`/`FlowField`, `ExperienceSystem`, `EnemyProjectileManager`, `CombatEffectsSystem`, `GameAudioSystem`, the 2.5D renderers (`ArenaCamera`, `SceneMeshRenderer`, `BillboardRenderer`, `ArenaLighting`), the obstacle list and `ArenaDebugOverlay`; `GameplayScreen` creates it and reacts to gameplay events on the `EventBus` (player death → world simulation/drawing and HUD stop immediately while the player plays `Die` centered on a black background, then a game-over `MessageBoxScreen` opens once `Player.IsDeathAnimationFinished` without darkening the background; level-up → `LevelUpScreen`)
- Update order is significant: player → spawner → `grid.Rebuild` → `flowField.Update` → enemies (each gets neighbors and a flow direction via `EnemyContext`) → item (updated before weapons so an engaged item can suppress weapon attacks via `Item.SuppressesWeaponAttack`) → weapons → enemy projectiles → orbs → combat effects → position clamps → obstacle collisions (`ObstacleCollisionResolver`) → mass collisions (`BodyCollisionResolver`) → camera (always last)
- Draw order: `ArenaScene.Draw` sets the letterboxed 3D `Viewport` from `GlobalTransformation` (HUD and menus stay 2D `SpriteBatch` on top) and clears color+depth. While the player is alive it draws opaque ground/walls/obstacles (`SceneMeshRenderer`), queues unit shadows, ground zones (`DrawUnder`), enemies, orbs, player, projectiles, beams/swings (`DrawOver`), combat effects and world debug primitives into `BillboardRenderer`; after player death the arena is skipped entirely (only the dying player on a black background). It then flushes `BillboardRenderer`, restores the full viewport and draws the screen-space spawn timeline
- The arena spawner is driven by the mission spawn timeline (see above); world size lives in `ArenaConstants` (world defaults to 4000×4000 and can be resized by upgrades)
- Arena debug hotkeys: R reloads the JSON configs in place (values are copied into existing instances, so live objects pick changes up; `Player.ReloadConfig` re-resolves dash overrides, `Player.ReloadModel` re-bakes the character atlas from `render.json`, `IAudioService.Reload` re-bakes audio patches and reloads the synth rack, and the spawn timeline is reconfigured without resetting mission time), L toggles `ArenaDebugOverlay` (3D ground-projected flow-field arrows, blocked/unreachable cells, enemy headings and attack cones, plus a screen-space Gantt-style spawn timeline strip: phase lanes with type labels, next-batch ticks, one-shot event markers, axis and a "now" cursor), F1 opens `DebugMenuScreen` (pauses the run while on the screen stack; code-only Gum screens derived from `DebugScreen` in `Screens/`: toggles `Player.DebugInvulnerable` — tints the player light green — grants a level-up via `AddExperience`, `DebugUpgradeScreen` lists every upgrade from `GameConfig.Upgrades` in a `ScrollViewer` and applies picks immediately via `UpgradeManager.Apply`, and `DebugWaveScreen` raises `SpawnRequest` batches of 10/25/50/100 of a chosen enemy type)

## 2.5D rendering and obstacles

- Gameplay stays 2D on the ground plane (`Vector2` → world `(X, 0, Z)`; visual height such as `-Enemy.VisualYOffset` or projectile height maps to world `Y`). `Rubaska.Core/Rendering/` owns the visual-only 3D layer
- `ArenaCamera` uses fixed yaw/pitch (`render.json` `"camera"`, default 45° / 35.264°) and an orthographic projection sized by `orthographicHeight` (default 480 world units). `GetGroundPoint(virtualMousePos)` raycasts the cursor onto the `Y = 0` plane for aiming; `ScreenToGroundDirection` rotates movement (keyboard/D-pad/left stick) and right-stick aim so screen-up (W) always moves away from the camera (up-screen) regardless of camera yaw; `WorldBounds` clamping accounts for the rotated ground footprint; `ClampToWorld`/`ResetShake` behave as before
- `SceneMeshRenderer` draws the procedural-textured ground plane (`SetWorldSize`), border walls and box `Obstacle`s (`Game/Obstacle.cs`) with depth writes so obstacles occlude characters per pixel. Missions list static boxes in `"obstacles"` (`ObstacleConfig`: `x`, `y`, `width`, `depth`, `height`, `color`); `Obstacle.ApplyToGrid` marks `WorldGrid` unwalkable with an agent-radius margin and `ObstacleCollisionResolver` pushes `ICollisionBody` circles out of the boxes. `ArenaScene.OnWorldSizeChanged` re-applies obstacles to the rebuilt grid and resizes the ground mesh
- `BillboardRenderer` batches camera-facing quads (`VertexPositionColorTexture`) into a few draw calls: units (`DrawUnit`) use alpha clipping (`AlphaClip = 0.35`) + depth writes, grouped by texture, so 1000+ enemies need no per-sprite sorting; transparent sprites (`DrawSprite`), 3D beams (`DrawBeam3D`, used by ray gun/minigun/lightning/debug lines) and flat ground decals (`DrawGroundDecal`, used by blob shadows, auras, damage zones, shield and sword arcs) are depth-tested without depth writes and sorted back-to-front
- The player character is a 3D model baked at load into a sprite atlas: `ICharacterModel` (`Rendering/Models/`) is implemented by `ProceduralCharacterModel` (default primitive gunslinger with procedural Idle/Run/Die poses) and `AssetCharacterModel` (content `Model` via `CharacterModelFactory` when `characters/<type>.json` `"model"` names an asset). `CharacterBaker` renders all directions × clip frames into a `RenderTarget2D` (`render.json` `"character"`), producing a `BakedCharacterSet`; `Player` advances clip time in `Update` (including the death clip) and picks the camera-relative direction from movement/aim
- `ArenaLighting` uploads ambient + directional sun + the strongest `maxPointLights` (default 8, from muzzle flashes, beams, flashes, lightning, orbitals) to `Effects/Arena3D.fx`; units also cast soft ground-decal blob shadows scaled by visual height

## Player dash

- Every character has the built-in dash (`DashAbility` in `Game/Abilities/DashAbility.cs`, owned by `Player`): a fixed-distance burst along the current move input or the last move direction when standing still, granting invulnerability (`Player.IsInvulnerable`) and blocking active-weapon attacks (`AttackHeld` is suppressed in `ArenaScene.ReadWeaponInput`) for its duration
- Balance lives in `DashConfig` (`Config/DashConfig.cs`): defaults in `player.json` `"dash"` (`distance`, `duration`, `cooldown`, `weightBonus`), optionally overridden per field in `characters/<type>.json` `"dash"` via `DashConfigOverride`; `DashAbility` reads the live config and `Player.Stats` (`DashCooldownMultiplier`, `DashDistanceMultiplier`)

## Player item slot

- The player has one additional item slot (`Player.Item`, empty = null) next to the weapon slots; an item is either active (engaged through the item input) or passive (works while equipped). Equipping another item replaces the current one (`Player.EquipItem` brackets the swap with `Item.OnEquipped`/`OnUnequipped`; `Player.ConsumeItem` empties the slot, used by one-shot items)
- Item definitions live in `Config/items/<id>.json` (`ItemConfig`: `name`, `behavior`, `active`, `tint`, behavior-specific fields) and are loaded by `GameConfig.Items` like weapons/enemies; `ItemFactory` picks the behavior class by the `"behavior"` key. Built-in keys: `shield` (active), `medCapsule` (passive); unknown behaviors are rejected with a console message
- `characters/<type>.json` `"startingItem"` equips an item at run start (`ArenaScene` equips it after the starting weapons)
- The shield is held up while the item input is held (`InputState.IsUseItemHeld` — rebindable `InputAction.UseItem`, default E, gamepad left trigger); the cone faces the same world-space aim as the active weapon (`ItemInput`/`ItemContext` are fed before `WeaponSystem.Update` in `ArenaScene`). While raised it blocks contact damage from sources inside its cone (`Player.TakeDamage(damage, sourcePosition)` + `Collision2D.IsPointInCone`), `EnemyProjectile.TryHit` deactivates projectiles swallowed by the cone, and `Item.SuppressesWeaponAttack` blocks active-weapon attacks
- Pressing attack while the shield is raised (`ItemInput.AttackPressed` via `InputState.IsAttackPressed`, new presses only) triggers a push on `pushCooldown` seconds (modified by `Player.Stats.ShieldCooldownMultiplier`): enemies in the shield cone receive a linearly fading knockback impulse (`Enemy.ApplyKnockback` over `pushDuration`, speed = `pushForce * ShieldPushMultiplier * pushMassReference / enemy.Mass`) and chain it through `WorldGrid` to unvisited neighbors behind them within `pushChainRadius`, scaled by `pushChainFalloff` per link
- The med capsule is one-shot: `Player.TakeDamage` zeroes health, then asks `Item.TryPreventDeath` before killing the player — the capsule heals `healFraction` of max health, plays the power-up feedback and consumes itself; only if no item prevents death does `PlayerDied` fire
- The HUD's third ability slot (`HudConstants.AbilitySlotCount`) draws the equipped item (tint icon + name above the slot, `Item.CooldownRatio` overlay) and highlights while an active item is engaged (`Item.IsEngaged`)

## Mass and body collisions

- `Player` and `Enemy` implement `ICollisionBody` (`Game/Physics/ICollisionBody.cs`); `BodyCollisionResolver` (`Game/Physics/BodyCollisionResolver.cs`) resolves player-vs-enemy overlap after movement and world clamps, querying neighbors through `WorldGrid`
- Bodies use circles derived from `BoundingRectangle` (center = bounds center, radius = half width) and cannot overlap: the heavier body pushes the lighter one, and ties go to the player. A stationary heavy body blocks lighter movers
- The push adds a speed bonus on top of depenetration scaled by `clamp(pusherMass / targetMass, 1, maxPushRatio)` (`player.json` `"collision"` section); a body pinned against the world border transfers the remaining push back to the other body
- Player mass = `(characters/<type>.json "mass" ?? player.json "mass") * Player.Stats.MassMultiplier + (dash active ? dash "weightBonus" : 0)`; enemy mass comes from `enemies/<type>.json` `"mass"` (default 10). Enemy-vs-enemy spacing still uses the soft `separationRadius`/`separationSpeed` steering in `EnemyMovement`

## Event bus

- Gameplay notifications go through the static typed `EventBus` (`Game/EventBus.cs`): producers call `EventBus.Raise(new SomeEvent(...))` from anywhere, consumers `EventBus.Subscribe<SomeEvent>(handler)` / `Unsubscribe<SomeEvent>(handler)`
- Events are queued and dispatched once per frame: `RubaskaGame.Update` calls `EventBus.Flush()` after `base.Update`, so the moment an event happens is decoupled from its handling; events raised by handlers during a flush are deferred to the next frame, and events with no subscribers are dropped on raise
- Event payloads live in `Game/GameEvents.cs` (`EnemyKilled`, `EnemyDamaged`, `LightningChainArc`, `PlayerDamaged`, `PlayerDied`, `PlayerLeveledUp`, `WorldSizeChanged`); `SpawnRequest` (`Game/SpawnTimeline.cs`) doubles as the spawn payload
- Current wiring: `ArenaScene` subscribes in `LoadContent` to `EnemyKilled` (drops XP orbs), `PlayerDamaged` (camera shake), `PlayerDied` (returns enemies/projectiles/orbs/effects to their pools and unclamps/resets camera shake), `SpawnRequest` (places enemy batches) and `WorldSizeChanged` (rebuilds grid, flow field and camera bounds), removing them in `Unload()`; `CombatEffectsSystem` subscribes to `EnemyDamaged`, `EnemyKilled` and `LightningChainArc` (visuals only); `GameAudioSystem` subscribes to `EnemyDamaged`, `EnemyKilled`, `LightningChainArc`, `PlayerDamaged`, `PlayerDied` and `PlayerLeveledUp` (audio cues only); `GameplayScreen` subscribes to `PlayerDied` (game over) and `PlayerLeveledUp` (level-up queue) and unsubscribes in `UnloadContent`
- Bus rules: notifications only — damage application, pickups and other state mutations stay direct method calls (contact/projectile hits, orb pickup → `Player.AddExperience`); payloads are data snapshots and must never keep references to pooled objects (enemies, projectiles)

## Pathfinding and spatial queries

- `WorldGrid` — fixed-cell grid over the world: walkable flags plus per-cell enemy buckets rebuilt every frame; `GetEnemiesNear(position, radius, results)` is the broad-phase for weapons, enemy separation and contact checks
- `FlowField` — Dijkstra integration field flooded from the player's cell (cardinal cost 10, diagonal 14, no corner cutting); rebuilt only when the player changes cell; enemies steer with `GetDirection(position)`. If the player's cell is inside an obstacle margin, `FindNearestWalkable` retargets to the closest walkable cell within 3 cells
- When a worldSize upgrade fires `WorldSizeChanged` on the `EventBus`, `ArenaScene` rebuilds the grid, flow field and camera bounds from scratch

## Weapons

- `WeaponSystem` owns the player's weapons plus pooled player projectiles (`PlayerProjectile`) and damage zones, and resolves hits (grid broad-phase, then circle-vs-bounds via `Enemy.IntersectsCircle`)
- The concrete class is picked by `"behavior"` in `weapons/<type>.json` through `WeaponFactory`: `projectile`, `aura`, `groundZone`, `orbital`, `sword`, `rifle`, `rayGun`, `minigun`; unknown keys fall back to `projectile`
- `"targeting"` modes for projectile/groundZone: `nearest`, `random`, `randomDirection`, `playerDirection`, `playerPosition`
- Combat effect fields in `weapons/<type>.json`: `"damageType"` (`physical`, `magic`, `fire`, `ice`, `electricity`, `explosion`), `"hitEffect"` (visual hit key, falls back to `"behavior"`), `"deathEffect"` (visual death key, falls back to `"damageType"`), `"sound"` (audio cue key, falls back to `"behavior"`; also supported on `enemies/<type>.json` and `items/<id>.json`), and `"effect"` (either a string id referencing `Config/effects/status/<id>.json`, an inline `StatusEffectConfig` object, or omitted to fall back to a `status/<damageType>.json` config if one exists)
- `"active": true` puts the weapon in the single manually aimed active slot (`WeaponSystem.ActiveWeapon`, equipped at run start via `characters/<type>.json` `startingActiveWeapon`); granting another active weapon replaces the current one. A character's optional `startingPassiveWeapon` grants a passive weapon at run start (no fallback when omitted — the character starts with no passive weapon). `ArenaScene` builds a per-frame `WeaponInput` (world-space aim from the mouse cursor raycast onto the ground plane via `ArenaCamera.GetGroundPoint` or the gamepad right stick, attack held, reload pressed)
- Equip lifecycle: `WeaponSystem` calls `Weapon.OnEquipped(player)` / `OnUnequipped(player)` when an active weapon enters or leaves the slot. Equipment slows go into `Player.SpeedModifiers` (`SpeedModifierSet`, keyed by source and multiplied with `PlayerStats.MoveSpeedMultiplier`) rather than mutating `Player.Stats` directly
- Built-in active behaviors (`ActiveWeapon` subclasses): `sword` (melee cone of `coneAngleDegrees` within `radius`, hit-testing enemy bounds) and `rifle` (held-trigger projectile stream with random `spreadDegrees`, `magazineSize` and `reloadTime`, auto-reloads when empty or on the reload input)
- Heavy active weapons (`SpinUpWeapon` subclasses) share the `spinUpTime`/`spinDownTime` ramp (progress shown in `CooldownRatio`), `holsterSpeedMultiplier` while carried and `firingSpeedMultiplier` replacing it while the trigger is held: `rayGun` (continuous hitscan beam of `radius` × `beamWidth` piercing all enemies on each `tickInterval`) and `minigun` (rapid stream of thin hitscan tracer beams every `cooldown` seconds with random `spreadDegrees`, stopping at the first enemy along each line unless `pierce`/`weaponPierce` is stacked)
- Base `Weapon` is a cooldown timer calling `Fire`; persistent weapons (aura, orbitals) and active weapons override `Update` entirely. Each weapon instance carries `WeaponStats` for per-weapon upgrade modifiers; global modifiers live in `Player.Stats` (`PlayerStats`, additive multipliers starting at 1)
- Drawing is split: `DrawUnder` (ground decals for zones/auras/shield cones) and `DrawOver` (billboards and 3D beams for orbitals/projectiles/beams/swings), both emitting into `BillboardRenderer`

## Combat effects and status effects

- Every weapon hit passes an immutable `DamageInfo` (`Effects/Combat/DamageInfo.cs`: amount, `DamageType`, world-space direction, source position, resolved `StatusEffectConfig`, run `EffectModifiers`, hit/death keys) to `Enemy.TakeDamage(DamageInfo, WorldGrid, List<Enemy>)`; `PlayerProjectile` and `DamageZone` store it across frames. `PlayerStats.DamageMultiplier` scales direct weapon hits only, never status effect damage
- `CombatEffectsSystem` (`Effects/Combat/`) owns preallocated arrays of particles, expanding flashes and jagged chain-lightning bolts (updated via `GameTime`, drawn above `WeaponSystem.DrawOver`); the menu `ParticleManager` is untouched
- Hit effects implement `IHitEffect` (discovered by `CombatEffectRegistry<IHitEffect>` via reflection, `"default"` fallback): a directional cone burst + flash configured by `Config/effects/hit/<key>.json`, rate-limited per enemy by the config's `cooldown`
- Death effects implement `IDeathEffect` (`CombatEffectRegistry<IDeathEffect>`, built-ins `default`, `explosion`, `ice`), configured by `Config/effects/death/<key>.json`. When the config sets `"hideBody": true` (explosion, ice), the enemy skips the `Die` flipbook and returns to the pool immediately; the `MonsterKilled` sound and XP orb drop always happen
- Status effects (`Game/StatusEffects/`, namespace `Rubaska.Core.StatusEffects`) are composed per enemy in `EnemyStatusEffects`:
  - `fire` (`BurnStatusEffect`): stacks up to `maxStacks` (each stack adds `damagePerSecond`), reapplying refreshes the shared `duration` timer for all stacks; burn kills raise death effect `fire`
  - `ice` (`ChillStatusEffect`): additive movement slow per stack applied through `Enemy.StatusSpeedMultiplier` in `walk`/`jump`/`charge`; at `maxStacks` the enemy is stunned for `stunDuration` (no movement or attacks), ice hits during stun are ignored, and stacks reset to 0 when the stun ends
  - `electricity` (`ShockStatusEffect`): instant chain lightning to up to `maxJumps` nearest unvisited enemies within `chainRadius` for flat `damage` with no falloff, gated by a per-enemy `cooldown`; chained hits do not trigger further chains and use the dedicated `WeaponContext.ChainBuffer` so weapon `QueryBuffer` iterations are never clobbered
- Living enemies draw burn (orange) and chill (light blue) semi-transparent billboard overlays from the status config's `tint`/`overlayAlpha` using `AnimationPlayer.CurrentSourceRect` without advancing animation time

## Experience, leveling, and upgrades

- Killed enemies drop pooled orbs (`ExperienceSystem`) that magnet-pull to the player (`experience.json`: `pickupRadius`/`pickupSpeed`); the xp curve is `baseXpToLevel + xpPerLevel * (level - 1)`
- A `PlayerLeveledUp` event queues one `LevelUpScreen` per pending level: the game pauses, `UpgradeManager.GetOffers` deals `cardCount` distinct weighted picks and rolls a shape from the `Config/shapes.json` pool for each card (`UpgradeOffer`; empty pool falls back to a single cell), and a card is chosen with keys 1–N or a click
- Picking a card opens `ShapePlacementScreen` when the `UpgradeConstants.UseUpgradeBoard` flag (`Config/UpgradeConstants.cs`, currently `false`) is true: the card's shape (`UpgradeShape` — polyomino rows of `X`/`.` text with precomputed rotations) must be placed on the run's `UpgradeBoard` (10×10, lives in `ArenaScene`); left click places, R / right click rotates, Esc skips and the upgrade is lost — the effect applies only after a successful placement, and placed cells are tinted by the upgrade's target color (shared `UpgradeTargetColors` palette). While the flag is `false`, picking a card applies the upgrade immediately without opening the board
- `UpgradeManager` holds per-run state: stack counts (stacking has no limit), enemy speed/damage multipliers, the world-size multiplier, and player/weapon stats written through effect handlers
- Effect handlers are `IUpgradeEffect` implementations discovered by `UpgradeEffectsRegistry` via lazy reflection (plugins can add assemblies through `RegisterAssembly`; a later registration overrides the same key). Built-in keys: player (`moveSpeed`, `maxHealth`, `dashCooldown`, `dashDistance`, `mass`), shield (`shieldCooldown`, `shieldPushForce` — offered only while a shield is equipped), global weapon (`damage`, `cooldown`, `area`), projectile (`projectileCount`, `projectileSpeed`), per-weapon (`weaponDamage`, `weaponCooldown`, `weaponArea`, `weaponProjectiles`, `weaponPierce`, `weaponOrbitals`, `weaponDuration` — offered only while the player owns the `"weapon"` from the upgrade entry), enemy (`enemySpeed`, `enemyDamage`), arena (`worldSize`), and `grantWeapon`
- Elemental upgrades (`Game/Upgrades/EffectUpgradeEffects.cs`, derived from `DamageTypeUpgradeEffect`) mutate `UpgradeManager.Effects` (`EffectModifiers`) and are offered only while the player owns at least one weapon with the matching `damageType` (`WeaponSystem.HasDamageType`): fire (`burnDamage`, `burnDuration`, `burnMaxStacks`), ice (`iceSlow`, `iceDuration`, `iceStunDuration`), electricity (`lightningJumps`, `lightningRadius`, `lightningCooldown`)
- An upgrade whose effect key has no handler is skipped with a console message, so a bad `upgrades.json` entry cannot break a run

## Camera, HUD, and shared helpers

- `ArenaCamera` (`Rendering/ArenaCamera.cs`): lerped follow centered on the player's ground position (velocity lookahead is supported via `TargetVelocity`/`LookaheadTime` but disabled with `CameraConstants.LookaheadTime = 0`), clamped to world bounds unless `ClampToWorld` is false (disabled on player death so the player is centered even at map edges), decaying shake impulses (`ResetShake` clears them); the camera shakes by subscribing to `PlayerDamaged` on the `EventBus`. The legacy `Camera2D` (`Game/Camera.cs`) is no longer used by `ArenaScene`
- `Hud` draws the health bar, XP bar and ability slots from `HudConstants` using the shared `Sprites/blank` texture while the player is alive; the first slot shows the active weapon's name, cooldown/reload overlay and magazine ammo, the second shows the dash icon, cooldown overlay and ready highlight
- `ObjectPool<T>`: stack-based, optionally prewarmed, not thread-safe; used for enemies, projectiles, damage zones and orbs. The pool never resets items — callers initialize right after `Get()` (usually via `Reset`)
- `PlayerProjectile` (Weapons) and `EnemyProjectile` (Enemies) share the abstract `Projectile` base (`Game/Projectile.cs`): movement, lifetime and drawing live there, faction hit logic stays in the derived classes, and each faction keeps its own pool and collision path. Circle-vs-rectangle and thick-segment-vs-rectangle (beams) tests go through the shared `Collision2D` helper (`Enemy.IntersectsCircle`, both projectile factions, `RayGunWeapon`, `MinigunWeapon`)
- `Animation`/`AnimationPlayer` drive enemy flipbook sprite strips (Idle/Run/Die per sprite folder); `AnimationPlayer.Advance(elapsed)` is called from `Enemy.Update` (rendering only reads `CurrentSourceRect`); the player instead uses the baked `BakedCharacterSet` clips; player and enemies derive their `BoundingRectangle` from the frame size

## Screens and input

- `ScreenManager` (a `DrawableGameComponent`) keeps a stack of `GameScreen`s: only the topmost uncovered screen gets `HandleInput`; `IsPopup` screens darken what is below instead of hiding it (unless `MessageBoxScreen` is created with `darkenBackground: false`); transitions use `ScreenState` plus `TransitionOnTime`/`TransitionOffTime`; `AddScreen` and removing the top screen call `InputState.ResetInput()` so held attacks or mouse releases from the previous screen cannot click UI or fire weapons (mouse clicks count only when both press and release happen after the reset)
- Rendering targets a fixed 800×480 base resolution; `ScalePresentationArea` letterboxes it into the real backbuffer via `GlobalTransformation`, and `InputState` receives the inverted matrix so mouse/touch map back to game coordinates
- Menu screens build on `MenuScreen`/`MenuEntry`; `MessageBoxScreen` is the generic confirm popup (also used for game over with `darkenBackground: false` so the fallen player stays fully visible)
- `InputState` unifies keyboard, gamepad, mouse and touch for up to 4 players and exposes high-level queries (`IsMenuSelect/Up/Down`, `IsPauseGame`, `IsUIClicked`, `IsAttackHeld`, `IsReloadPressed`, `CurrentMousePosition`, new-press helpers) plus a virtual cursor moved by stick/arrows; rebindable keyboard actions live in `InputBindings` (attack defaults to Space + LMB/RT, reload to T + gamepad X, dash to LeftShift + gamepad A)
- `VirtualGamePad` (on-screen touch controls) exists in `Inputs/` but is not currently wired into any screen

## Audio and synthesis

- Audio lives in `Rubaska.Core/Audio/` (namespace `Rubaska.Core.Audio`). `RubaskaGame` owns a single `LibPdAudioService` (`IAudioService` game service, built on the `LibPDBinding` NuGet package), initializes it in `LoadContent`, pumps `Update(gameTime)` once per frame after `EventBus.Flush()`, and applies `RubaskaSettings` volume/mute through `AudioSettingsApplier`
- `IAudioService` supports two modes: offline baking of one-shot Pure Data patches into MonoGame `SoundEffect`s (`AudioConfig.Baked`), and real-time streaming of `Audio/Patches/Main.pd` through OpenAL (`AudioConfig.Synth`). `AudioServiceExtensions.PlayCue` picks the first available path: real-time rack slot → baked `SoundEffect` → legacy `Content/Sounds` fallback (`AudioConfig.Fallbacks`) → silence. `.pd` patches are optional; the game runs normally with none present. `Audio/Patches/Player/OrbPickup.pd` is a self-contained baked one-shot example (`[r trigger]` or the clickable `[bng]` → `vline~` envelopes, `[r gain]` master volume, `[r reset]`, `dac~`)
- `Main.pd` (shipped in `Audio/Patches/`) hosts 32 identical `switch~`-gated voice subpatches `v0`..`v31` (covers the `MaxVoices` clamp of 32) so idle slots use no DSP time; `LibPdVoice` slots send `$0-v{i}-trigger`/`start`/`release`/`stop`/`reset`/`gain`/`pan`/`on` plus the params `pitch` (osc frequency multiplier), `spin` (0..1 loop-level weight) and `firing` (0/1 noise layer). Each voice is a small param-driven synth: `osc~ 220 * pitch` plus a `noise~` burst layer gated by `firing`, a `vline~` one-shot envelope fed by `trigger`, a sustain latch set by `start`/`release`/`stop`/`reset`, constant-power `cos`/`sin` pan and a gain stage into a stereo `dac~`; a `loadbang` seeds the `pan`/`gain`/`spin`/`firing` defaults so an un-driven voice is silent but never undefined. Keep all 32 voices byte-identical except the index (edit one and regenerate the rest). `duration <= 0` marks a continuous loop (minigun, ray gun, aura, orbitals, shield) stopped via `ISynthVoice.Stop`; note `.pd` text escapes `$` as `\$` and msg commas as `\,`, and any `#X` element (even comments) shifts `connect` indices
- `OpenAlStreamOutput` owns a dedicated `ALCcontext` on MonoGame's `ALCdevice` (MonoGame pre-allocates all 256 sources on its own context) and restores the caller's context after every call. `Pd` instances are rooted for the process lifetime and never passed to `Pd.Dispose()` (`LibPDBinding` 0.15.0 multi-instance free/finalizers are unsafe); every `Patch` handle is explicitly disposed on the game thread. `LibPdAudioService` also installs its own `libpd_set_printhook` delegate kept in a `static readonly` field: LibPDBinding registers its internal print-hook delegate with native libpd unrooted, so after any full GC the binding's delegate is collected and the next libpd print (any error/warning) terminates the process ("callback was made on a garbage collected delegate") — the rooted replacement hook prevents this, so never demote it to an instance member or drop the reference
- Weapons, items, enemy behaviors, player movement (dash, footsteps, shield block) and UI screens trigger cues directly through `IAudioService.PlayCue` (injected via `WeaponContext`/`ItemContext`/`EnemyContext`); event-driven combat/player cues go through `GameAudioSystem`

## Settings, localization, and particles

- `RubaskaGame.IsMobile`/`IsDesktop` static flags drive platform branches: settings storage, fullscreen, mouse visibility, backbuffer size (desktop defaults to 1280×768 windowed)
- `SettingsManager<T>` wraps an `ISettingsStorage` (Desktop/Mobile/Console implementations); two instances are registered as game services: `RubaskaSettings` (fullscreen, language index, menu particle effect) and `RubaskaLeaderboard`; `SettingsScreen` saves on every `PropertyChanged`
- Localization uses .resx satellite assemblies (`Localization/Resources.*.resx`); `LocalizationManager` discovers supported cultures from the satellites and sets the thread culture at startup from the saved language index; UI strings come from the generated `Resources` class
- `ParticleManager` is a game service with built-in effects (`Confetti`, `Explosions`, `Fireworks`, `Sparkles`); used by menu/settings screens only — gameplay combat effects use `CombatEffectsSystem` (see above)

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

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rubaska.Core.Config;
using Rubaska.Core.Debugging;
using Rubaska.Core.Effects;
using Rubaska.Core.Enemies;
using Rubaska.Core.Inputs;
using Rubaska.Core.Items;
using Rubaska.Core.Physics;
using Rubaska.Core.Upgrades;
using Rubaska.Core.Weapons;

namespace Rubaska.Core.Scene;

class ArenaScene
{
    private ContentManager _content;
    private Camera2D _camera;
    private Texture2D _blankTexture;

    private Player _player;
    private UpgradeManager _upgrades;
    private UpgradeBoard _board;
    private List<Enemy> _enemies;
    private WorldGrid _grid;
    private FlowField _flowField;
    private Vector2 _lastAimDirection = Vector2.UnitX;
    private readonly List<Enemy> _neighborBuffer = new List<Enemy>();
    private ArenaDebugOverlay _debugOverlay;
    private WeaponSystem _weaponSystem;
    private ExperienceSystem _experienceSystem;
    private EnemyProjectileManager _enemyProjectiles;
    private EnemyContext _enemyContext;
    private BodyCollisionResolver _collisionResolver;
    private ItemContext _itemContext;
    private Texture2D _itemCircleTexture;
    private CombatEffectsSystem _combatEffects;

	// TODO: Create EnemyManager. It will hold active enemies and enemies object pool
    private ObjectPool<Enemy> _enemyPool;
    private readonly Random _random = new Random();
    private float _spawnTimer;
    private SpawnTimeline _spawnTimeline;
    private readonly Dictionary<(string EnemyType, EnemyStatMultipliers Multipliers), EnemyConfig> _scaledEnemyConfigs =
        new Dictionary<(string EnemyType, EnemyStatMultipliers Multipliers), EnemyConfig>();

    public Player Player => _player;
    public UpgradeManager Upgrades => _upgrades;
    public UpgradeBoard Board => _board;
    public WeaponSystem WeaponSystem => _weaponSystem;
    public MissionConfig Mission { get; private set; }

    public void LoadContent(ContentManager content, GraphicsDevice graphicsDevice, Vector2 viewSize, CharacterConfig character, MissionConfig mission)
    {
        _content = content;
        Mission = mission;
        _blankTexture = content.Load<Texture2D>("Sprites/blank");

        var viewport = new Viewport(0, 0, (int)viewSize.X, (int)viewSize.Y);

        Vector2 center = new Vector2(ArenaConstants.WorldWidth / 2f, ArenaConstants.WorldHeight / 2f);

        _player = new Player(content, center, character);

        _weaponSystem = new WeaponSystem(_player);
        _weaponSystem.LoadContent(graphicsDevice);
        if (!string.IsNullOrEmpty(character.StartingPassiveWeapon))
            _weaponSystem.AddWeapon(character.StartingPassiveWeapon);
        if (!string.IsNullOrEmpty(character.StartingActiveWeapon))
            _weaponSystem.AddWeapon(character.StartingActiveWeapon);

        _itemContext = new ItemContext { Player = _player };
        _itemCircleTexture = TextureFactory.CreateCircle(graphicsDevice, 64, false);
        if (!string.IsNullOrEmpty(character.StartingItem))
            EquipStartingItem(character.StartingItem);

        _upgrades = new UpgradeManager(_player, _weaponSystem);
        _weaponSystem.EffectModifiers = _upgrades.Effects;
        _board = new UpgradeBoard();

        _combatEffects = new CombatEffectsSystem();
        _combatEffects.LoadContent(graphicsDevice, content);

        _camera = new Camera2D(viewport, new Rectangle(0, 0, (int)_upgrades.WorldWidth, (int)_upgrades.WorldHeight));
        _camera.LookaheadTime = CameraConstants.LookaheadTime;

        _enemyProjectiles = new EnemyProjectileManager();
        _enemyProjectiles.LoadContent(graphicsDevice);

        _enemyContext = new EnemyContext
        {
            Player = _player,
            Upgrades = _upgrades,
            Projectiles = _enemyProjectiles,
            Random = _random,
            Neighbors = _neighborBuffer,
        };

        _enemyPool = new ObjectPool<Enemy>(() => new Enemy(content), prewarmCount: 8);

        _enemies = new List<Enemy>();

        _spawnTimeline = new SpawnTimeline();
        _spawnTimeline.Configure(mission.Spawner);

        _camera.Target = _player.Position;
        _camera.Position = _player.Position - viewSize / 2f;

        _grid = new WorldGrid((int)_upgrades.WorldWidth, (int)_upgrades.WorldHeight, ArenaConstants.PathGridCellSize);
        _flowField = new FlowField(_grid);

        _experienceSystem = new ExperienceSystem();
        _experienceSystem.LoadContent(graphicsDevice);

        _collisionResolver = new BodyCollisionResolver(GameConfig.Player.Collision);

        _debugOverlay = new ArenaDebugOverlay(_grid, _flowField, _enemies, _spawnTimeline, viewSize);
        _debugOverlay.LoadContent(content);

        EventBus.Subscribe<EnemyKilled>(OnEnemyKilled);
        EventBus.Subscribe<PlayerDamaged>(OnPlayerDamaged);
        EventBus.Subscribe<SpawnRequest>(OnSpawnRequested);
        EventBus.Subscribe<WorldSizeChanged>(OnWorldSizeChanged);
    }

    /// <summary>Removes this scene's EventBus subscriptions; call before the scene is dropped.</summary>
    public void Unload()
    {
        _combatEffects?.Unload();
        EventBus.Unsubscribe<EnemyKilled>(OnEnemyKilled);
        EventBus.Unsubscribe<PlayerDamaged>(OnPlayerDamaged);
        EventBus.Unsubscribe<SpawnRequest>(OnSpawnRequested);
        EventBus.Unsubscribe<WorldSizeChanged>(OnWorldSizeChanged);
    }

    public void Update(GameTime gameTime, InputState inputState)
    {
        if (inputState.IsNewKeyPress(Keys.R, null, out _))
        {
            GameConfig.Load();
            RefreshScaledEnemyConfigs();
            _player.ReloadConfig();
            _spawnTimeline.Configure(Mission.Spawner);
        }

        _player.Update(gameTime, inputState);

        UpdateSpawner(gameTime);

	// TODO: Decrease update frequency
        _grid.Rebuild(_enemies);
        _flowField.Update(_player.Position);

        _enemyContext.Elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        foreach (Enemy enemy in _enemies)
        {
            _grid.GetEnemiesNear(enemy.Position, enemy.SeparationRadius, _neighborBuffer);
            _enemyContext.Enemy = enemy;
            _enemyContext.PathDirection = _flowField.GetDirection(enemy.Position);
            enemy.Update(_enemyContext);
        }

        for (int i = _enemies.Count - 1; i >= 0; i--)
        {
            if (!_enemies[i].IsRemovable)
                continue;

            _enemyPool.Return(_enemies[i]);
            _enemies.RemoveAt(i);
        }

        WeaponInput weaponInput = ReadWeaponInput(inputState);
        _itemContext.Grid = _grid;
        _itemContext.Input = new ItemInput
        {
            AimDirection = weaponInput.AimDirection,
            UseItemHeld = inputState.IsUseItemHeld() && !_player.Dash.IsDashing,
            AttackPressed = inputState.IsAttackPressed() && !_player.Dash.IsDashing,
        };
        _player.Item?.Update(gameTime, _itemContext);

        if (_player.Item != null && _player.Item.SuppressesWeaponAttack)
            weaponInput.AttackHeld = false;

        _weaponSystem.Update(gameTime, weaponInput, _enemies, _grid);

        _enemyProjectiles.Update(gameTime, _player, _upgrades);

        _experienceSystem.Update(gameTime, _player);
        _combatEffects.Update(gameTime);

        ClampPlayerPosition();
        ClampEnemyPositions();

        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _collisionResolver.ResolvePlayerEnemies(_player, _grid,
            new Rectangle(0, 0, (int)_upgrades.WorldWidth, (int)_upgrades.WorldHeight), elapsed);

        _camera.Target = _player.Position;
        _camera.TargetVelocity = _player.Velocity;
        _camera.Update(gameTime);

        _debugOverlay.Update(inputState);
    }

    private WeaponInput ReadWeaponInput(InputState inputState)
    {
        Vector2 aim = Vector2.Zero;

        GamePadState gamePad = inputState.CurrentGamePadStates[0];
        if (gamePad.IsConnected)
        {
            Vector2 stick = gamePad.ThumbSticks.Right;
            aim = new Vector2(stick.X, -stick.Y);
            if (aim.LengthSquared() < 0.25f)
                aim = Vector2.Zero;
        }

        if (aim == Vector2.Zero && RubaskaGame.IsDesktop)
        {
            Vector2 mouseWorld = Vector2.Transform(inputState.CurrentMousePosition, Matrix.Invert(_camera.Transform));
            aim = mouseWorld - _player.Position;
        }

        if (aim.LengthSquared() >= 1f)
            _lastAimDirection = Vector2.Normalize(aim);

        return new WeaponInput
        {
            AimDirection = _lastAimDirection,
            AttackHeld = inputState.IsAttackHeld() && !_player.Dash.IsDashing,
            ReloadPressed = inputState.IsReloadPressed(),
        };
    }

    private void EquipStartingItem(string itemType)
    {
        ItemConfig config = GameConfig.GetItem(itemType);
        if (config == null)
        {
            Console.WriteLine($"Unknown item type '{itemType}'.");
            return;
        }

        Item item = ItemFactory.Create(itemType, config);
        if (item != null)
            _player.EquipItem(item);
    }

    private void OnWorldSizeChanged(WorldSizeChanged evt)
    {
        _grid = new WorldGrid((int)evt.Width, (int)evt.Height, ArenaConstants.PathGridCellSize);
        _flowField = new FlowField(_grid);
        _debugOverlay.SetField(_grid, _flowField);
        _camera.WorldBounds = new Rectangle(0, 0, (int)evt.Width, (int)evt.Height);
    }

    private void UpdateSpawner(GameTime gameTime)
    {
        if (_spawnTimeline.HasSchedule)
        {
            _spawnTimeline.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            return;
        }

        _spawnTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_spawnTimer > 0f)
            return;

        _spawnTimer = ArenaConstants.EnemySpawnInterval;

        for (int i = 0; i < ArenaConstants.EnemySpawnBatchSize && _enemies.Count < ArenaConstants.MaxEnemies; i++)
            SpawnEnemy(GetSpawnPosition(ArenaConstants.EnemySpawnRingRadius), PickEnemyType());
    }

    private void OnSpawnRequested(SpawnRequest request)
    {
        float ringRadius = request.RingRadius ?? ArenaConstants.EnemySpawnRingRadius;

        for (int i = 0; i < request.Count && _enemies.Count < ArenaConstants.MaxEnemies; i++)
            SpawnEnemy(GetSpawnPosition(ringRadius), request.EnemyType, request.StatMultipliers);
    }

    private void OnEnemyKilled(EnemyKilled evt)
    {
        _experienceSystem.SpawnOrb(evt.Position, evt.XpReward);
    }

    private void OnPlayerDamaged(PlayerDamaged evt)
    {
        _camera.Shake(CameraConstants.DamageShakeIntensity);
    }

    private void SpawnEnemy(Vector2 position, string enemyType, EnemyStatMultipliers statMultipliers = null)
    {
        Enemy enemy = _enemyPool.Get();
        enemy.Reset(position, ResolveEnemyConfig(enemyType, statMultipliers), _enemyContext);
        _enemies.Add(enemy);
    }

    private EnemyConfig ResolveEnemyConfig(string enemyType, EnemyStatMultipliers statMultipliers)
    {
        EnemyConfig baseConfig = GameConfig.GetEnemy(enemyType);
        if (statMultipliers == null || statMultipliers.IsIdentity)
            return baseConfig;

        var key = (enemyType ?? GameConfig.DefaultEnemyType, statMultipliers);
        if (!_scaledEnemyConfigs.TryGetValue(key, out EnemyConfig scaled))
        {
            scaled = new EnemyConfig();
            _scaledEnemyConfigs.Add(key, scaled);
        }

        scaled.CopyFrom(baseConfig);
        statMultipliers.ApplyTo(scaled);
        return scaled;
    }

    private void RefreshScaledEnemyConfigs()
    {
        foreach (KeyValuePair<(string EnemyType, EnemyStatMultipliers Multipliers), EnemyConfig> pair in _scaledEnemyConfigs)
        {
            pair.Value.CopyFrom(GameConfig.GetEnemy(pair.Key.EnemyType));
            pair.Key.Multipliers.ApplyTo(pair.Value);
        }
    }

    private string PickEnemyType()
    {
        float totalWeight = 0f;
        foreach (KeyValuePair<string, EnemyConfig> pair in GameConfig.Enemies)
            totalWeight += MathF.Max(pair.Value.SpawnWeight, 0f);

        if (totalWeight <= 0f)
            return GameConfig.DefaultEnemyType;

        float roll = (float)_random.NextDouble() * totalWeight;
        foreach (KeyValuePair<string, EnemyConfig> pair in GameConfig.Enemies)
        {
            roll -= MathF.Max(pair.Value.SpawnWeight, 0f);
            if (roll <= 0f)
                return pair.Key;
        }

        return GameConfig.DefaultEnemyType;
    }

    private Vector2 GetSpawnPosition(float ringRadius)
    {
        float angle = (float)(_random.NextDouble() * MathHelper.TwoPi);
        Vector2 offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * ringRadius;
        Vector2 position = _player.Position + offset;

        position.X = MathHelper.Clamp(position.X, 0f, _upgrades.WorldWidth);
        position.Y = MathHelper.Clamp(position.Y, 0f, _upgrades.WorldHeight);

        return position;
    }

    private void ClampPlayerPosition()
    {
        Vector2 playerPosition = _player.Position;
        playerPosition.X = MathHelper.Clamp(playerPosition.X, 0f, _upgrades.WorldWidth);
        playerPosition.Y = MathHelper.Clamp(playerPosition.Y, 0f, _upgrades.WorldHeight);
        _player.Position = playerPosition;
    }

    private void ClampEnemyPositions()
    {
        foreach (Enemy enemy in _enemies)
        {
            Vector2 enemyPosition = enemy.Position;
            enemyPosition.X = MathHelper.Clamp(enemyPosition.X, 0f, _upgrades.WorldWidth);
            enemyPosition.Y = MathHelper.Clamp(enemyPosition.Y, 0f, _upgrades.WorldHeight);
            enemy.Position = enemyPosition;
        }
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch, Matrix globalTransform)
    {
        spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, _camera.Transform * globalTransform);

        DrawWorldGrid(spriteBatch);
        DrawWorldBorder(spriteBatch);

        _weaponSystem.DrawUnder(gameTime, spriteBatch);

        _player.Item?.DrawUnder(gameTime, spriteBatch, _itemCircleTexture);

        foreach (Enemy enemy in _enemies)
            enemy.Draw(gameTime, spriteBatch);

        _experienceSystem.Draw(gameTime, spriteBatch);

        _player.Draw(gameTime, spriteBatch);

        _enemyProjectiles.Draw(spriteBatch);

        _weaponSystem.DrawOver(gameTime, spriteBatch);

        _combatEffects.Draw(spriteBatch);

        _debugOverlay.ViewPosition = _camera.Position;
        _debugOverlay.Draw(spriteBatch);

        spriteBatch.End();
    }

    private void DrawWorldGrid(SpriteBatch spriteBatch)
    {
        int worldWidth = (int)_upgrades.WorldWidth;
        int worldHeight = (int)_upgrades.WorldHeight;

        for (int x = 0; x <= worldWidth; x += ArenaConstants.GridCellSize)
            spriteBatch.Draw(_blankTexture, new Rectangle(x, 0, 1, worldHeight), ArenaConstants.GridColor);

        for (int y = 0; y <= worldHeight; y += ArenaConstants.GridCellSize)
            spriteBatch.Draw(_blankTexture, new Rectangle(0, y, worldWidth, 1), ArenaConstants.GridColor);
    }

    private void DrawWorldBorder(SpriteBatch spriteBatch)
    {
        int thickness = ArenaConstants.BorderThickness;
        int worldWidth = (int)_upgrades.WorldWidth;
        int worldHeight = (int)_upgrades.WorldHeight;

        spriteBatch.Draw(_blankTexture, new Rectangle(0, 0, worldWidth, thickness), ArenaConstants.BorderColor);
        spriteBatch.Draw(_blankTexture, new Rectangle(0, worldHeight - thickness, worldWidth, thickness), ArenaConstants.BorderColor);
        spriteBatch.Draw(_blankTexture, new Rectangle(0, 0, thickness, worldHeight), ArenaConstants.BorderColor);
        spriteBatch.Draw(_blankTexture, new Rectangle(worldWidth - thickness, 0, thickness, worldHeight), ArenaConstants.BorderColor);
    }
}

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;
using Rubaska.Core.Debugging;
using Rubaska.Core.Effects;
using Rubaska.Core.Enemies;
using Rubaska.Core.Inputs;
using Rubaska.Core.Items;
using Rubaska.Core.Physics;
using Rubaska.Core.Rendering;
using Rubaska.Core.Upgrades;
using Rubaska.Core.Weapons;

namespace Rubaska.Core.Scene;

class ArenaScene
{
    private const float ObstacleAgentRadius = 18f;

    private ContentManager _content;
    private GraphicsDevice _graphicsDevice;
    private Vector2 _viewSize;
    private ArenaCamera _camera;
    private ArenaLighting _lighting;
    private SceneMeshRenderer _meshRenderer;
    private BillboardRenderer _billboardRenderer;
    private Effect _arenaEffect;
    private Texture2D _blankTexture;
    private Texture2D _shadowTexture;
    private List<Obstacle> _obstacles;
    private ObstacleCollisionResolver _obstacleResolver;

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
    private IAudioService _audio;
    private GameAudioSystem _audioSystem;
    private readonly TimeSlowdownSystem _timeSlowdown = new TimeSlowdownSystem();
    private GameTime _simulationTime;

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
        _graphicsDevice = graphicsDevice;
        _viewSize = viewSize;
        _audio = content.ServiceProvider.GetService(typeof(IAudioService)) as IAudioService;
        Mission = mission;
        _blankTexture = content.Load<Texture2D>("Sprites/blank");
        _arenaEffect = content.Load<Effect>("Effects/Arena3D");

        Rectangle worldBounds = new Rectangle(0, 0, (int)ArenaConstants.WorldWidth, (int)ArenaConstants.WorldHeight);
        Vector2 center = new Vector2(ArenaConstants.WorldWidth / 2f, ArenaConstants.WorldHeight / 2f);

        _lighting = new ArenaLighting();
        _meshRenderer = new SceneMeshRenderer();
        _meshRenderer.LoadContent(graphicsDevice, _arenaEffect);
        _billboardRenderer = new BillboardRenderer();
        _billboardRenderer.LoadContent(graphicsDevice, _arenaEffect);
        _shadowTexture = TextureFactory.CreateCircle(graphicsDevice, 32, false);

        BakedCharacterSet playerModel = BakePlayerModel(character);
        _player = new Player(content, center, character, playerModel, _audio);

        _weaponSystem = new WeaponSystem(_player, _audio);
        _weaponSystem.LoadContent(graphicsDevice);
        if (!string.IsNullOrEmpty(character.StartingPassiveWeapon))
            _weaponSystem.AddWeapon(character.StartingPassiveWeapon);
        if (!string.IsNullOrEmpty(character.StartingActiveWeapon))
            _weaponSystem.AddWeapon(character.StartingActiveWeapon);

        _itemContext = new ItemContext { Player = _player, Audio = _audio };
        _itemCircleTexture = TextureFactory.CreateCircle(graphicsDevice, 64, false);
        if (!string.IsNullOrEmpty(character.StartingItem))
            EquipStartingItem(character.StartingItem);

        _upgrades = new UpgradeManager(_player, _weaponSystem);
        _weaponSystem.EffectModifiers = _upgrades.Effects;
        _board = new UpgradeBoard();

        _combatEffects = new CombatEffectsSystem();
        _combatEffects.LoadContent(graphicsDevice, content);

        _audioSystem = new GameAudioSystem(_audio);
        _audioSystem.LoadContent();

        _timeSlowdown.LoadContent();
        _simulationTime = new GameTime();

        _camera = new ArenaCamera(worldBounds)
        {
            ViewSize = viewSize,
            LookaheadTime = CameraConstants.LookaheadTime,
            Target = _player.Position,
        };
        _camera.Configure(GameConfig.Render.Camera, snapToTarget: true);

        _enemyProjectiles = new EnemyProjectileManager();
        _enemyProjectiles.LoadContent(graphicsDevice);

        _enemyContext = new EnemyContext
        {
            Player = _player,
            Upgrades = _upgrades,
            Projectiles = _enemyProjectiles,
            Random = _random,
            Neighbors = _neighborBuffer,
            Audio = _audio,
        };

        _enemyPool = new ObjectPool<Enemy>(() => new Enemy(content), prewarmCount: 8);
        _enemies = new List<Enemy>();

        _spawnTimeline = new SpawnTimeline();
        _spawnTimeline.Configure(mission.Spawner);

        _obstacles = Obstacle.BuildList(mission.Obstacles);
        _obstacleResolver = new ObstacleCollisionResolver();

        _grid = new WorldGrid((int)_upgrades.WorldWidth, (int)_upgrades.WorldHeight, ArenaConstants.PathGridCellSize);
        ApplyObstaclesToGrid();
        _flowField = new FlowField(_grid);
        _meshRenderer.SetWorldSize(_upgrades.WorldWidth, _upgrades.WorldHeight);

        _experienceSystem = new ExperienceSystem { Audio = _audio };
        _experienceSystem.LoadContent(graphicsDevice);

        _collisionResolver = new BodyCollisionResolver(GameConfig.Player.Collision);

        _debugOverlay = new ArenaDebugOverlay(_grid, _flowField, _enemies, _spawnTimeline, viewSize);
        _debugOverlay.LoadContent(content);

        EventBus.Subscribe<EnemyKilled>(OnEnemyKilled);
        EventBus.Subscribe<PlayerDamaged>(OnPlayerDamaged);
        EventBus.Subscribe<PlayerDied>(OnPlayerDied);
        EventBus.Subscribe<SpawnRequest>(OnSpawnRequested);
        EventBus.Subscribe<WorldSizeChanged>(OnWorldSizeChanged);
    }

    /// <summary>Removes this scene's EventBus subscriptions; call before the scene is dropped.</summary>
    public void Unload()
    {
        _combatEffects?.Unload();
        _audioSystem?.Unload();
        _timeSlowdown.Unload();
        _audio?.StopAllSynth();
        EventBus.Unsubscribe<EnemyKilled>(OnEnemyKilled);
        EventBus.Unsubscribe<PlayerDamaged>(OnPlayerDamaged);
        EventBus.Unsubscribe<PlayerDied>(OnPlayerDied);
        EventBus.Unsubscribe<SpawnRequest>(OnSpawnRequested);
        EventBus.Unsubscribe<WorldSizeChanged>(OnWorldSizeChanged);
    }

    public void Update(GameTime gameTime, InputState inputState)
    {
        if (inputState.IsNewKeyPress(Keys.R, null, out _))
        {
            GameConfig.Load();
            _audio?.Reload();
            RefreshScaledEnemyConfigs();
            _player.ReloadConfig();
            _player.ReloadModel(BakePlayerModel(_player.Character));
            _camera.Configure(GameConfig.Render.Camera);
            _lighting.Configure(GameConfig.Render.Lighting);
            _spawnTimeline.Configure(Mission.Spawner);
        }

        GameTime simulationTime = _player.IsAlive ? _timeSlowdown.Update(gameTime) : gameTime;
        _simulationTime = simulationTime;

        _player.Update(simulationTime, inputState, _camera);

        if (!_player.IsAlive)
        {
            UpdateDeathCamera(gameTime);
            return;
        }

        UpdateSpawner(simulationTime);

	// TODO: Decrease update frequency
        _grid.Rebuild(_enemies);
        _flowField.Update(_player.Position);

        _enemyContext.Elapsed = (float)simulationTime.ElapsedGameTime.TotalSeconds;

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
        _player.SetAimDirection(weaponInput.AimDirection);
        _itemContext.Grid = _grid;
        _itemContext.Input = new ItemInput
        {
            AimDirection = weaponInput.AimDirection,
            UseItemHeld = inputState.IsUseItemHeld() && !_player.Dash.IsDashing,
            AttackPressed = inputState.IsAttackPressed() && !_player.Dash.IsDashing,
        };
        _player.Item?.Update(simulationTime, _itemContext);

        if (_player.Item != null && _player.Item.SuppressesWeaponAttack)
            weaponInput.AttackHeld = false;

        _weaponSystem.Update(simulationTime, weaponInput, _enemies, _grid);

        _enemyProjectiles.Update(simulationTime, _player, _upgrades, _audio);

        _experienceSystem.Update(simulationTime, _player);
        _combatEffects.Update(simulationTime);

        Rectangle worldRect = new Rectangle(0, 0, (int)_upgrades.WorldWidth, (int)_upgrades.WorldHeight);
        ClampPlayerPosition();
        ClampEnemyPositions();

        _obstacleResolver.Resolve(_player, _obstacles, worldRect);
        foreach (Enemy enemy in _enemies)
        {
            if (enemy.IsAlive)
                _obstacleResolver.Resolve(enemy, _obstacles, worldRect);
        }

        float elapsed = (float)simulationTime.ElapsedGameTime.TotalSeconds;
        _collisionResolver.ResolvePlayerEnemies(_player, _grid, worldRect, elapsed);

        _camera.Target = _player.Position;
        _camera.TargetVelocity = _player.Velocity;
        _camera.Update(simulationTime);

        _debugOverlay.Update(inputState);
    }

    private WeaponInput ReadWeaponInput(InputState inputState)
    {
        Vector2 aim = Vector2.Zero;

        GamePadState gamePad = inputState.CurrentGamePadStates[0];
        if (gamePad.IsConnected)
        {
            Vector2 stick = gamePad.ThumbSticks.Right;
            Vector2 screenAim = new Vector2(stick.X, -stick.Y);
            if (screenAim.LengthSquared() >= 0.25f)
                aim = _camera.ScreenToGroundDirection(screenAim);
        }

        if (aim == Vector2.Zero && RubaskaGame.IsDesktop)
        {
            Vector2? mouseWorld = _camera.GetGroundPoint(inputState.CurrentMousePosition);
            if (mouseWorld.HasValue)
                aim = mouseWorld.Value - _player.Position;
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

    private BakedCharacterSet BakePlayerModel(CharacterConfig character)
    {
        return CharacterBaker.Bake(_graphicsDevice, _content, _arenaEffect,
            character.Model, GameConfig.Render.Camera, GameConfig.Render.Character);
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
        ApplyObstaclesToGrid();
        _flowField = new FlowField(_grid);
        _debugOverlay.SetField(_grid, _flowField);
        _meshRenderer.SetWorldSize(evt.Width, evt.Height);
        _camera.WorldBounds = new Rectangle(0, 0, (int)evt.Width, (int)evt.Height);
    }

    private void ApplyObstaclesToGrid()
    {
        foreach (Obstacle obstacle in _obstacles)
            obstacle.ApplyToGrid(_grid, ObstacleAgentRadius);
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

        if (!_player.IsAlive)
            return;

        TimeSlowdownConfig slowDown = GameConfig.Player.DamageTimeSlowdown;
        EventBus.Raise(new TimeSlowdownRequested(slowDown.Duration, slowDown.SlowdownFraction));
    }

    private void OnPlayerDied(PlayerDied evt)
    {
        _timeSlowdown.Reset();

        foreach (Enemy enemy in _enemies)
            _enemyPool.Return(enemy);
        _enemies.Clear();

        _weaponSystem.Clear();
        _enemyProjectiles.Clear();
        _experienceSystem.Clear();
        _combatEffects.Clear();

        _camera.ClampToWorld = false;
        _camera.ResetShake();
    }

    private void UpdateDeathCamera(GameTime gameTime)
    {
        _camera.Target = _player.Position;
        _camera.TargetVelocity = Vector2.Zero;
        _camera.Update(gameTime);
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
        float baseAngle = (float)(_random.NextDouble() * MathHelper.TwoPi);

        for (int attempt = 0; attempt < 8; attempt++)
        {
            float angle = baseAngle + attempt * 0.7f;
            Vector2 offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * ringRadius;
            Vector2 candidate = _player.Position + offset;
            candidate.X = MathHelper.Clamp(candidate.X, 0f, _upgrades.WorldWidth);
            candidate.Y = MathHelper.Clamp(candidate.Y, 0f, _upgrades.WorldHeight);

            if (!_grid.IsWalkable(_grid.WorldToCell(candidate)))
                continue;

            return candidate;
        }

        return _player.Position + new Vector2(MathF.Cos(baseAngle), MathF.Sin(baseAngle)) * ringRadius * 0.5f;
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
        Viewport previousViewport = _graphicsDevice.Viewport;
        PresentationParameters pp = _graphicsDevice.PresentationParameters;
        float scale = MathF.Max(0.0001f, globalTransform.M11);
        int viewportX = (int)MathF.Round(globalTransform.M41);
        int viewportY = (int)MathF.Round(globalTransform.M42);
        int viewportWidth = Math.Max(1, (int)MathF.Round(_viewSize.X * scale));
        int viewportHeight = Math.Max(1, (int)MathF.Round(_viewSize.Y * scale));

        if (viewportX + viewportWidth > pp.BackBufferWidth)
            viewportWidth = Math.Max(1, pp.BackBufferWidth - viewportX);
        if (viewportY + viewportHeight > pp.BackBufferHeight)
            viewportHeight = Math.Max(1, pp.BackBufferHeight - viewportY);

        _graphicsDevice.SetRenderTarget(null);
        _graphicsDevice.Viewport = new Viewport(viewportX, viewportY, viewportWidth, viewportHeight);
        _graphicsDevice.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Black, 1f, 0);

        _lighting.BeginFrame();
        _billboardRenderer.BeginFrame();

        if (!_player.IsAlive)
        {
            _player.Draw(_simulationTime, _billboardRenderer, _camera, _lighting);
        }
        else
        {
            _meshRenderer.Draw(_camera, _lighting, _obstacles);
            DrawUnitShadows();

            _weaponSystem.DrawUnder(_simulationTime, _billboardRenderer, _camera);
            _player.Item?.DrawUnder(_simulationTime, _billboardRenderer, _camera, _itemCircleTexture);

            foreach (Enemy enemy in _enemies)
                enemy.Draw(_billboardRenderer, _camera, _lighting);

            _experienceSystem.Draw(_simulationTime, _billboardRenderer, _camera);
            _player.Draw(_simulationTime, _billboardRenderer, _camera, _lighting);
            _enemyProjectiles.Draw(_billboardRenderer, _camera, _lighting);
            _weaponSystem.DrawOver(_simulationTime, _billboardRenderer, _camera, _lighting);
            _combatEffects.Draw(_billboardRenderer, _camera, _lighting);
            _debugOverlay.DrawWorld(_billboardRenderer, _camera, _blankTexture);
        }

        _billboardRenderer.Flush(_camera, _lighting);

        _graphicsDevice.Viewport = previousViewport;
        _debugOverlay.DrawScreen(spriteBatch, globalTransform);
    }

    private void DrawUnitShadows()
    {
        float opacity = _lighting.ShadowOpacity;

        if (_player.IsAlive)
        {
            rendererShadow(_player.Position, 38f, 22f, opacity);
        }

        foreach (Enemy enemy in _enemies)
        {
            float height = -enemy.VisualYOffset;
            float fade = MathHelper.Clamp(1f - height / 140f, 0.2f, 1f);
            float width = enemy.BoundingRectangle.Width * 1.25f;
            rendererShadow(enemy.Position, width, width * 0.55f, opacity * fade);
        }

        void rendererShadow(Vector2 position, float width, float depth, float alpha)
        {
            _billboardRenderer.DrawGroundDecal(_shadowTexture, null, position, 0.35f,
                width, depth, 0f, Color.Black * alpha);
        }
    }
}

using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rubaska.Core.Config;
using Rubaska.Core.Debugging;
using Rubaska.Core.Inputs;
using Rubaska.Core.Weapons;

namespace Rubaska.Core.Scene;

class ArenaScene
{
    private ContentManager _content;
    private Camera2D _camera;
    private Texture2D _blankTexture;

    private Player _player;
    private List<Enemy> _enemies;
    private WorldGrid _grid;
    private FlowField _flowField;
    private readonly List<Enemy> _neighborBuffer = new List<Enemy>();
    private ArenaDebugOverlay _debugOverlay;
    private WeaponSystem _weaponSystem;

    public CameraShakeOnPlayerDamageController camShakeOnPlayerDamaged { get; private set; }

    public Player Player => _player;

    public void LoadContent(ContentManager content, GraphicsDevice graphicsDevice, Vector2 viewSize)
    {
        _content = content;
        _blankTexture = content.Load<Texture2D>("Sprites/blank");

        var viewport = new Viewport(0, 0, (int)viewSize.X, (int)viewSize.Y);

        _camera = new Camera2D(viewport, new Rectangle(0, 0, ArenaConstants.WorldWidth, ArenaConstants.WorldHeight));
        _camera.LookaheadTime = CameraConstants.LookaheadTime;

        Vector2 center = new Vector2(ArenaConstants.WorldWidth / 2f, ArenaConstants.WorldHeight / 2f);

        _player = new Player(content, center);

        EnemyConfig defaultEnemy = GameConfig.GetEnemy(GameConfig.DefaultEnemyType);

        _enemies = new List<Enemy>
        {
            new Enemy(content, center + new Vector2(500f, 0f), defaultEnemy),
            new Enemy(content, center + new Vector2(-500f, 0f), defaultEnemy),
            new Enemy(content, center + new Vector2(0f, 500f), defaultEnemy),
            new Enemy(content, center + new Vector2(0f, -500f), defaultEnemy),
            new Enemy(content, center + new Vector2(350f, 350f), defaultEnemy),
        };

        _camera.Target = _player.Position;
        _camera.Position = _player.Position - viewSize / 2f;

        _grid = new WorldGrid(ArenaConstants.WorldWidth, ArenaConstants.WorldHeight, ArenaConstants.PathGridCellSize);
        _flowField = new FlowField(_grid);

        _weaponSystem = new WeaponSystem(_player);
        _weaponSystem.LoadContent(graphicsDevice);
        _weaponSystem.AddWeapon("magicMissile");
        _weaponSystem.AddWeapon("aura");
        _weaponSystem.AddWeapon("orbitals");
        _weaponSystem.AddWeapon("fireZone");

        _debugOverlay = new ArenaDebugOverlay(_grid, _flowField, _enemies);
        _debugOverlay.LoadContent(content);

        camShakeOnPlayerDamaged = new CameraShakeOnPlayerDamageController(_player, _camera);
    }

    public void Update(GameTime gameTime, InputState inputState)
    {
        if (inputState.IsNewKeyPress(Keys.R, null, out _))
            GameConfig.Load();

        _player.Update(gameTime, inputState);

	// TODO: Decrease update frequency
        _grid.Rebuild(_enemies);
        _flowField.Update(_player.Position);

        foreach (Enemy enemy in _enemies)
        {
            _grid.GetEnemiesNear(enemy.Position, enemy.SeparationRadius, _neighborBuffer);
            enemy.Update(gameTime, _player, _flowField.GetDirection(enemy.Position), _neighborBuffer);
        }

        _enemies.RemoveAll(enemy => enemy.IsRemovable);

        _weaponSystem.Update(gameTime, _enemies, _grid);

        ClampPlayerPosition();
        ClampEnemyPositions();

        _camera.Target = _player.Position;
        _camera.TargetVelocity = _player.Velocity;
        _camera.Update(gameTime);

        _debugOverlay.Update(inputState);
    }

    private void ClampPlayerPosition()
    {
        Vector2 playerPosition = _player.Position;
        playerPosition.X = MathHelper.Clamp(playerPosition.X, 0f, ArenaConstants.WorldWidth);
        playerPosition.Y = MathHelper.Clamp(playerPosition.Y, 0f, ArenaConstants.WorldHeight);
        _player.Position = playerPosition;
    }

    private void ClampEnemyPositions()
    {
        foreach (Enemy enemy in _enemies)
        {
            Vector2 enemyPosition = enemy.Position;
            enemyPosition.X = MathHelper.Clamp(enemyPosition.X, 0f, ArenaConstants.WorldWidth);
            enemyPosition.Y = MathHelper.Clamp(enemyPosition.Y, 0f, ArenaConstants.WorldHeight);
            enemy.Position = enemyPosition;
        }
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch, Matrix globalTransform)
    {
        spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, _camera.Transform * globalTransform);

        DrawWorldGrid(spriteBatch);
        DrawWorldBorder(spriteBatch);

        _weaponSystem.DrawUnder(gameTime, spriteBatch);

        foreach (Enemy enemy in _enemies)
            enemy.Draw(gameTime, spriteBatch);

        _player.Draw(gameTime, spriteBatch);

        _weaponSystem.DrawOver(gameTime, spriteBatch);

        _debugOverlay.Draw(spriteBatch);

        spriteBatch.End();
    }

    private void DrawWorldGrid(SpriteBatch spriteBatch)
    {
        for (int x = 0; x <= ArenaConstants.WorldWidth; x += ArenaConstants.GridCellSize)
            spriteBatch.Draw(_blankTexture, new Rectangle(x, 0, 1, ArenaConstants.WorldHeight), ArenaConstants.GridColor);

        for (int y = 0; y <= ArenaConstants.WorldHeight; y += ArenaConstants.GridCellSize)
            spriteBatch.Draw(_blankTexture, new Rectangle(0, y, ArenaConstants.WorldWidth, 1), ArenaConstants.GridColor);
    }

    private void DrawWorldBorder(SpriteBatch spriteBatch)
    {
        int thickness = ArenaConstants.BorderThickness;

        spriteBatch.Draw(_blankTexture, new Rectangle(0, 0, ArenaConstants.WorldWidth, thickness), ArenaConstants.BorderColor);
        spriteBatch.Draw(_blankTexture, new Rectangle(0, ArenaConstants.WorldHeight - thickness, ArenaConstants.WorldWidth, thickness), ArenaConstants.BorderColor);
        spriteBatch.Draw(_blankTexture, new Rectangle(0, 0, thickness, ArenaConstants.WorldHeight), ArenaConstants.BorderColor);
        spriteBatch.Draw(_blankTexture, new Rectangle(ArenaConstants.WorldWidth - thickness, 0, thickness, ArenaConstants.WorldHeight), ArenaConstants.BorderColor);
    }
}

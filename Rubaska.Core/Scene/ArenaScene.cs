using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;
using Rubaska.Core.Inputs;

namespace Rubaska.Core.Scene;

class ArenaScene
{
    private ContentManager _content;
    private Camera2D _camera;
    private Texture2D _blankTexture;

    private Player _player;

    public void LoadContent(ContentManager content, Vector2 viewSize)
    {
        _content = content;
        _blankTexture = content.Load<Texture2D>("Sprites/blank");

        var viewport = new Viewport(0, 0, (int)viewSize.X, (int)viewSize.Y);

        _camera = new Camera2D(viewport, new Rectangle(0, 0, ArenaConstants.WorldWidth, ArenaConstants.WorldHeight));
        _camera.LookaheadTime = CameraConstants.LookaheadTime;

        _player = new Player(content, new Vector2(ArenaConstants.WorldWidth / 2f, ArenaConstants.WorldHeight / 2f));

        _camera.Target = _player.Position;
        _camera.Position = _player.Position - viewSize / 2f;
    }

    public void Update(GameTime gameTime, InputState inputState)
    {
        _player.Update(gameTime, inputState);

        ClampPlayerPosition();

        _camera.Target = _player.Position;
        _camera.TargetVelocity = _player.Velocity;
        _camera.Update(gameTime);
    }

    private void ClampPlayerPosition()
    {
        Vector2 playerPosition = _player.Position;
        playerPosition.X = MathHelper.Clamp(playerPosition.X, 0f, ArenaConstants.WorldWidth);
        playerPosition.Y = MathHelper.Clamp(playerPosition.Y, 0f, ArenaConstants.WorldHeight);
        _player.Position = playerPosition;
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch, Matrix globalTransform)
    {
        spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, _camera.Transform * globalTransform);

        DrawWorldGrid(spriteBatch);
        DrawWorldBorder(spriteBatch);
        _player.Draw(gameTime, spriteBatch);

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

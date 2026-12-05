using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rubaska.Core.Config;
using Rubaska.Core.Inputs;

namespace Rubaska.Core.Scene;

class ArenaScene
{
    private ContentManager _content;
    private Camera2D _camera;
    private Texture2D _blankTexture;

    private Vector2 _placeholderPlayerPosition;

    public void LoadContent(ContentManager content, Viewport viewport)
    {
        _content = content;
        _blankTexture = content.Load<Texture2D>("Sprites/blank");

        _camera = new Camera2D(viewport, new Rectangle(0, 0, ArenaConstants.WorldWidth, ArenaConstants.WorldHeight));

        _placeholderPlayerPosition = new Vector2(ArenaConstants.WorldWidth / 2f, ArenaConstants.WorldHeight / 2f);
        _camera.Target = _placeholderPlayerPosition;
        _camera.Position = _placeholderPlayerPosition - new Vector2(viewport.Width, viewport.Height) / 2f;
    }

    public void Update(GameTime gameTime, InputState inputState)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

        Vector2 direction = Vector2.Zero;

        KeyboardState keyboard = inputState.CurrentKeyboardStates[0];
        if (keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up))
            direction.Y -= 1f;
        if (keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down))
            direction.Y += 1f;
        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left))
            direction.X -= 1f;
        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right))
            direction.X += 1f;

        GamePadState gamePad = inputState.CurrentGamePadStates[0];
        if (gamePad.IsConnected)
            direction += new Vector2(gamePad.ThumbSticks.Left.X, -gamePad.ThumbSticks.Left.Y);

        if (direction.LengthSquared() > 1f)
            direction.Normalize();

        _placeholderPlayerPosition += direction * PlayerConstants.Speed * deltaTime;
        _placeholderPlayerPosition.X = MathHelper.Clamp(_placeholderPlayerPosition.X, 0f, ArenaConstants.WorldWidth);
        _placeholderPlayerPosition.Y = MathHelper.Clamp(_placeholderPlayerPosition.Y, 0f, ArenaConstants.WorldHeight);

        _camera.Target = _placeholderPlayerPosition;
        _camera.Update(gameTime);
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch, Matrix globalTransform)
    {
        spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, _camera.Transform * globalTransform);

        DrawWorldGrid(spriteBatch);
        DrawWorldBorder(spriteBatch);
        DrawPlaceholderPlayer(spriteBatch);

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

    private void DrawPlaceholderPlayer(SpriteBatch spriteBatch)
    {
        int half = PlayerConstants.Size / 2;
        var bounds = new Rectangle(
            (int)_placeholderPlayerPosition.X - half,
            (int)_placeholderPlayerPosition.Y - half,
            PlayerConstants.Size,
            PlayerConstants.Size);

        spriteBatch.Draw(_blankTexture, bounds, Color.Orange);
    }
}

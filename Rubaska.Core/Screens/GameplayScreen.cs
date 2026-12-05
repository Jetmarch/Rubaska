using System;
using Rubaska.Core.Inputs;
using Rubaska.Core.Scene;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;

namespace Rubaska.Screens;

partial class GameplayScreen : GameScreen
{
    ContentManager content;

    float pauseAlpha;

    private SpriteBatch spriteBatch;

    private ArenaScene scene;

    private GamePadState currentGamePadState;
    private GamePadState previousGamePadState;

    public GameplayScreen()
    {
        TransitionOnTime = TimeSpan.FromSeconds(1.5);
        TransitionOffTime = TimeSpan.FromSeconds(0.5);
    }

    public override void LoadContent()
    {
        base.LoadContent();

        if (content == null)
            content = new ContentManager(ScreenManager.Game.Services, "Content");

        spriteBatch = ScreenManager.SpriteBatch;

        MediaPlayer.IsRepeating = true;
        MediaPlayer.Play(content.Load<Song>("Sounds/Music"));

        scene = new ArenaScene();
        scene.LoadContent(content, ScreenManager.GraphicsDevice.Viewport);

        ScreenManager.Game.ResetElapsedTime();
    }

    public override void UnloadContent()
    {
        content.Unload();
    }

    public override void Update(GameTime gameTime, bool otherScreenHasFocus,
                                                   bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, false);

        if (coveredByOtherScreen)
            pauseAlpha = Math.Min(pauseAlpha + 1f / 32, 1);
        else
            pauseAlpha = Math.Max(pauseAlpha - 1f / 32, 0);
    }

    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        ArgumentNullException.ThrowIfNull(inputState);

        base.HandleInput(gameTime, inputState);

        bool gamePadDisconnected = !currentGamePadState.IsConnected && previousGamePadState.IsConnected;

        if (inputState.IsPauseGame(ControllingPlayer) || gamePadDisconnected)
        {
            ScreenManager.AddScreen(new PauseScreen(), ControllingPlayer);
        }
        else
        {
            scene.Update(gameTime, inputState);

            previousGamePadState = currentGamePadState;
            currentGamePadState = inputState.CurrentGamePadStates[0];
        }
    }

    public override void Draw(GameTime gameTime)
    {
        ScreenManager.GraphicsDevice.Clear(ClearOptions.Target, Color.Black, 0, 0);

        scene.Draw(gameTime, spriteBatch, ScreenManager.GlobalTransformation);

        base.Draw(gameTime);

        if (TransitionPosition > 0 || pauseAlpha > 0)
        {
            float alpha = MathHelper.Lerp(1f - TransitionAlpha, 1f, pauseAlpha / 2);

            ScreenManager.FadeBackBufferToBlack(alpha);
        }
    }
}

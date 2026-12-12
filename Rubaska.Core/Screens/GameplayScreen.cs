using System;
using Rubaska.Core;
using Rubaska.Core.Config;
using Rubaska.Core.Inputs;
using Rubaska.Core.Localization;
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

    private ArenaScene arenaScene;
    private Hud hud;

    private GamePadState currentGamePadState;
    private GamePadState previousGamePadState;

    private const float GameOverDelay = 1.5f;

    private bool playerDied;
    private bool gameOverShown;
    private float gameOverTimer;

    private int pendingLevelUps;

    private readonly string characterType;
    private readonly string missionId;

    public GameplayScreen(string characterType, string missionId)
    {
        this.characterType = characterType;
        this.missionId = missionId;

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

        arenaScene = new ArenaScene();
        arenaScene.LoadContent(content, ScreenManager.GraphicsDevice, ScreenManager.BaseScreenSize,
            GameConfig.GetCharacter(characterType), GameConfig.GetMission(missionId));

        hud = new Hud(arenaScene.Player, arenaScene.WeaponSystem, ScreenManager.Font,
            content.Load<Texture2D>("Sprites/blank"), ScreenManager.BaseScreenSize);

        EventBus.Subscribe<PlayerDied>(OnPlayerDied);
        EventBus.Subscribe<PlayerLeveledUp>(OnPlayerLeveledUp);

        ScreenManager.Game.ResetElapsedTime();
    }

    public override void UnloadContent()
    {
        EventBus.Unsubscribe<PlayerDied>(OnPlayerDied);
        EventBus.Unsubscribe<PlayerLeveledUp>(OnPlayerLeveledUp);
        arenaScene.Unload();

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

        if (playerDied && !gameOverShown && !coveredByOtherScreen)
        {
            gameOverTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (gameOverTimer >= GameOverDelay)
            {
                gameOverShown = true;
                ShowGameOverScreen();
            }
        }
    }

    private void OnPlayerDied(PlayerDied evt)
    {
        playerDied = true;
    }

    private void OnPlayerLeveledUp(PlayerLeveledUp evt)
    {
        pendingLevelUps++;
    }

    private void ShowGameOverScreen()
    {
        MessageBoxScreen gameOverMessageBox = new MessageBoxScreen(Resources.YouDied, false, TimeSpan.Zero);

        gameOverMessageBox.Accepted += GameOverMessageBoxClosed;
        gameOverMessageBox.Cancelled += GameOverMessageBoxClosed;

        ScreenManager.AddScreen(gameOverMessageBox, ControllingPlayer);
    }

    private void GameOverMessageBoxClosed(object sender, PlayerIndexEventArgs e)
    {
        LoadingScreen.Load(ScreenManager, false, null, new BackgroundScreen(), new MainMenuScreen());
    }

    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        ArgumentNullException.ThrowIfNull(inputState);

        base.HandleInput(gameTime, inputState);

        if (pendingLevelUps > 0 && !playerDied)
        {
            pendingLevelUps--;
            ScreenManager.AddScreen(new LevelUpScreen(arenaScene.Upgrades, arenaScene.Board), ControllingPlayer);
            return;
        }

        bool gamePadDisconnected = !currentGamePadState.IsConnected && previousGamePadState.IsConnected;

        if (inputState.IsPauseGame(ControllingPlayer) || gamePadDisconnected)
        {
            ScreenManager.AddScreen(new PauseScreen(), ControllingPlayer);
        }
        else if (!playerDied && inputState.IsNewKeyPress(Keys.F1, ControllingPlayer, out _))
        {
            ScreenManager.AddScreen(new DebugMenuScreen(arenaScene.Player, arenaScene.Upgrades), ControllingPlayer);
        }
        else
        {
            arenaScene.Update(gameTime, inputState);

            previousGamePadState = currentGamePadState;
            currentGamePadState = inputState.CurrentGamePadStates[0];
        }
    }

    public override void Draw(GameTime gameTime)
    {
        ScreenManager.GraphicsDevice.Clear(ClearOptions.Target, Color.Black, 0, 0);

        arenaScene.Draw(gameTime, spriteBatch, ScreenManager.GlobalTransformation);

        hud.Draw(spriteBatch, ScreenManager.GlobalTransformation);

        base.Draw(gameTime);

        if (TransitionPosition > 0 || pauseAlpha > 0)
        {
            float alpha = MathHelper.Lerp(1f - TransitionAlpha, 1f, pauseAlpha / 2);

            ScreenManager.FadeBackBufferToBlack(alpha);
        }
    }
}

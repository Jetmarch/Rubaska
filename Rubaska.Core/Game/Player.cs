using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rubaska.Core.Config;
using Rubaska.Core.Inputs;

namespace Rubaska.Core;

class Player
{
    private const float GamePadDeadZoneSquared = 0.25f;
    private const string DefaultSpriteSet = "Sprites/Player";

    private readonly ContentManager content;

    private Animation idleAnimation;
    private Animation runAnimation;
    private Animation dieAnimation;

    private SpriteEffects flip = SpriteEffects.None;
    private AnimationPlayer sprite;

    private SoundEffect killedSound;
    private SoundEffect powerUpSound;

    private bool isAlive;
    public bool IsAlive => isAlive;

    public float Health { get; private set; }
    public float MaxHealth => (Character.MaxHealth ?? GameConfig.Player.MaxHealth) + Stats.MaxHealthBonus;

    public int Level { get; private set; } = 1;
    public float Experience { get; private set; }
    public float ExperienceToNextLevel => GameConfig.Experience.BaseXpToLevel
        + GameConfig.Experience.XpPerLevel * (Level - 1);

    public event EventHandler Damaged;
    public event EventHandler Died;
    public event EventHandler LeveledUp;

    public Vector2 Position { get; set; }

    public Vector2 Velocity { get; private set; }

    public PlayerStats Stats { get; } = new PlayerStats();

    public CharacterConfig Character { get; }

    private Vector2 movement;

    private Rectangle localBounds;
    public Rectangle BoundingRectangle
    {
        get
        {
            int left = (int)Math.Round(Position.X - sprite.Origin.X) + localBounds.X;
            int top = (int)Math.Round(Position.Y - sprite.Origin.Y) + localBounds.Y;

            return new Rectangle(left, top, localBounds.Width, localBounds.Height);
        }
    }

    private float powerUpTime;
    public bool IsPoweredUp => powerUpTime > 0.0f;

    private readonly Color[] poweredUpColors = {
        Color.Red,
        Color.Blue,
        Color.Orange,
        Color.Yellow,
    };

    public Player(ContentManager content, Vector2 position, CharacterConfig character)
    {
        this.content = content;
        Character = character;

        LoadContent();

        Reset(position);
    }

    private void LoadContent()
    {
        string spriteSet = Character.SpriteSet ?? DefaultSpriteSet;
        try
        {
            LoadAnimations(spriteSet);
        }
        catch (ContentLoadException) when (spriteSet != DefaultSpriteSet)
        {
            Console.WriteLine($"Sprite set '{spriteSet}' not found, falling back to '{DefaultSpriteSet}'.");
            LoadAnimations(DefaultSpriteSet);
        }

        int width = (int)(idleAnimation.FrameWidth * 0.4);
        int left = (idleAnimation.FrameWidth - width) / 2;
        int height = (int)(idleAnimation.FrameHeight * 0.8);
        int top = idleAnimation.FrameHeight - height;
        localBounds = new Rectangle(left, top, width, height);

        killedSound = content.Load<SoundEffect>("Sounds/PlayerKilled");
        powerUpSound = content.Load<SoundEffect>("Sounds/PlayerPowerUp");
    }

    private void LoadAnimations(string spriteSet)
    {
        idleAnimation = new Animation(content.Load<Texture2D>($"{spriteSet}/Idle"), 0.6f, true);
        runAnimation = new Animation(content.Load<Texture2D>($"{spriteSet}/Run"), 0.1f, true);
        dieAnimation = new Animation(content.Load<Texture2D>($"{spriteSet}/Die"), 0.1f, false);
    }

    public void Reset(Vector2 position)
    {
        Position = position;
        Velocity = Vector2.Zero;
        Stats.CopyFrom(Character.Stats);
        Health = MaxHealth;
        Level = 1;
        Experience = 0f;
        isAlive = true;
        sprite.PlayAnimation(idleAnimation);
    }

    public void Update(GameTime gameTime, InputState inputState)
    {
        if (!IsAlive)
            return;

        HandleInput(inputState);
        Move(gameTime);
    }

    private void HandleInput(InputState inputState)
    {
        movement = Vector2.Zero;

        GamePadState gamePad = inputState.CurrentGamePadStates[0];
        if (gamePad.IsConnected)
        {
            movement = new Vector2(gamePad.ThumbSticks.Left.X, -gamePad.ThumbSticks.Left.Y);

            if (movement.LengthSquared() < GamePadDeadZoneSquared)
                movement = Vector2.Zero;
        }

        KeyboardState keyboard = inputState.CurrentKeyboardStates[0];

        if (keyboard.IsKeyDown(InputBindings.Get(InputAction.MoveLeft)) || keyboard.IsKeyDown(Keys.Left) || gamePad.IsButtonDown(Buttons.DPadLeft))
            movement.X = -1.0f;
        if (keyboard.IsKeyDown(InputBindings.Get(InputAction.MoveRight)) || keyboard.IsKeyDown(Keys.Right) || gamePad.IsButtonDown(Buttons.DPadRight))
            movement.X = 1.0f;
        if (keyboard.IsKeyDown(InputBindings.Get(InputAction.MoveUp)) || keyboard.IsKeyDown(Keys.Up) || gamePad.IsButtonDown(Buttons.DPadUp))
            movement.Y = -1.0f;
        if (keyboard.IsKeyDown(InputBindings.Get(InputAction.MoveDown)) || keyboard.IsKeyDown(Keys.Down) || gamePad.IsButtonDown(Buttons.DPadDown))
            movement.Y = 1.0f;
    }

    private void Move(GameTime gameTime)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        Vector2 direction = movement;
        if (direction.LengthSquared() > 1.0f)
            direction.Normalize();

        Velocity = direction * (Character.Speed ?? GameConfig.Player.Speed) * Stats.MoveSpeedMultiplier;
        Position += Velocity * elapsed;

        if (IsPoweredUp)
            powerUpTime = Math.Max(0.0f, powerUpTime - elapsed);

        if (Velocity.LengthSquared() > 0.0004f)
            sprite.PlayAnimation(runAnimation);
        else
            sprite.PlayAnimation(idleAnimation);
    }

    public void TakeDamage(float damage)
    {
        if (!IsAlive)
            return;

        Health -= damage;
        Damaged?.Invoke(this, EventArgs.Empty);
        if (Health <= 0)
        {
            Health = 0;
            OnKilled();
        }
    }

    public void Heal(float amount)
    {
        if (!IsAlive)
            return;

        Health = Math.Min(MaxHealth, Health + amount);
    }

    public void AddExperience(float amount)
    {
        if (!IsAlive)
            return;

        Experience += amount;
        while (Experience >= ExperienceToNextLevel)
        {
            Experience -= ExperienceToNextLevel;
            Level++;
            LeveledUp?.Invoke(this, EventArgs.Empty);
        }
    }

    public void OnKilled()
    {
        isAlive = false;
        killedSound.Play();
        sprite.PlayAnimation(dieAnimation);
        Died?.Invoke(this, EventArgs.Empty);
    }

    internal void PowerUp()
    {
        powerUpTime = GameConfig.Player.MaxPowerUpTime;
        powerUpSound.Play();
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (Velocity.X > 0)
            flip = SpriteEffects.FlipHorizontally;
        else if (Velocity.X < 0)
            flip = SpriteEffects.None;

        Color color;
        if (IsPoweredUp)
        {
            float t = ((float)gameTime.TotalGameTime.TotalSeconds + powerUpTime / GameConfig.Player.MaxPowerUpTime) * 20.0f;
            int colorIndex = (int)t % poweredUpColors.Length;
            color = poweredUpColors[colorIndex];
        }
        else
        {
            color = Color.White;
        }

        sprite.Draw(gameTime, spriteBatch, Position, flip, color);
    }
}

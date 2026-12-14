using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rubaska.Core.Abilities;
using Rubaska.Core.Config;
using Rubaska.Core.Inputs;
using Rubaska.Core.Items;
using Rubaska.Core.Physics;

namespace Rubaska.Core;

class Player : ICollisionBody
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
    public float Mass => (Character.Mass ?? GameConfig.Player.Mass) * Stats.MassMultiplier
        + (Dash.IsDashing ? dashConfig.WeightBonus : 0f);

    public int Level { get; private set; } = 1;
    public float Experience { get; private set; }
    public float ExperienceToNextLevel => GameConfig.Experience.BaseXpToLevel
        + GameConfig.Experience.XpPerLevel * (Level - 1);

    public Vector2 Position { get; set; }
    public Vector2 Velocity { get; private set; }

    public PlayerStats Stats { get; } = new PlayerStats();

    public SpeedModifierSet SpeedModifiers { get; } = new SpeedModifierSet();

    private readonly DashConfig dashConfig = new DashConfig();
    public DashAbility Dash { get; private set; }
    public bool DebugInvulnerable { get; set; }
    public bool IsInvulnerable => DebugInvulnerable || Dash.IsInvulnerable;

    /// <summary>The item in the player's additional item slot, or null when the slot is empty.</summary>
    public Item Item { get; private set; }

    public CharacterConfig Character { get; }

    private Vector2 movement;
    private Vector2 lastMoveDirection = Vector2.UnitX;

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

        ResolveDashConfig();
        Dash = new DashAbility(dashConfig);

        LoadContent();

        Reset(position);
    }

    /// <summary>Re-resolves character overrides against the reloaded global config.</summary>
    public void ReloadConfig()
    {
        ResolveDashConfig();
    }

    private void ResolveDashConfig()
    {
        if (Character.Dash != null)
            Character.Dash.ApplyTo(dashConfig, GameConfig.Player.Dash);
        else
            dashConfig.CopyFrom(GameConfig.Player.Dash);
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
        SpeedModifiers.Clear();
        Dash.Reset();
        Item = null;
        lastMoveDirection = Vector2.UnitX;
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

        if (inputState.IsDashPressed())
            Dash.TryStart(movement.LengthSquared() > 0.0001f ? movement : lastMoveDirection, Stats);

        Move((float)gameTime.ElapsedGameTime.TotalSeconds);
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

        if (movement.LengthSquared() > 0.0001f)
            lastMoveDirection = movement;
    }

    private void Move(float elapsed)
    {
        Vector2 direction = movement;
        if (direction.LengthSquared() > 1.0f)
            direction.Normalize();

        Vector2 moveVelocity = direction * (Character.Speed ?? GameConfig.Player.Speed)
            * Stats.MoveSpeedMultiplier * SpeedModifiers.CombinedMultiplier;

        Velocity = Dash.Update(elapsed, moveVelocity, Stats);
        Position += Velocity * elapsed;

        if (IsPoweredUp)
            powerUpTime = Math.Max(0.0f, powerUpTime - elapsed);

        if (Dash.IsDashing || Velocity.LengthSquared() > 0.0004f)
            sprite.PlayAnimation(runAnimation);
        else
            sprite.PlayAnimation(idleAnimation);
    }

    /// <summary>
    /// Equips an item in the additional item slot, replacing (and unequipping)
    /// the current one.
    /// </summary>
    public void EquipItem(Item item)
    {
        Item?.OnUnequipped(this);
        Item = item;
        Item?.OnEquipped(this);
    }

    /// <summary>Empties the item slot, e.g. when a one-shot item is consumed.</summary>
    public void ConsumeItem()
    {
        EquipItem(null);
    }

    /// <summary>True when the equipped item blocks damage from the given world position (a raised shield cone).</summary>
    public bool IsDamageBlockedFrom(Vector2 sourcePosition)
    {
        return Item != null && Item.BlocksDamageFrom(sourcePosition);
    }

    public void TakeDamage(float damage, Vector2? sourcePosition = null)
    {
        if (!IsAlive || IsInvulnerable)
            return;

        if (sourcePosition.HasValue && IsDamageBlockedFrom(sourcePosition.Value))
            return;

        Health -= damage;
        EventBus.Raise(new PlayerDamaged(damage));
        if (Health <= 0)
        {
            Health = 0;

            if (Item != null && Item.TryPreventDeath(this))
                return;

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
            EventBus.Raise(new PlayerLeveledUp(Level));
        }
    }

    public void OnKilled()
    {
        isAlive = false;
        killedSound.Play();
        sprite.PlayAnimation(dieAnimation);
        EventBus.Raise(new PlayerDied());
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
        else if (DebugInvulnerable)
        {
            color = Color.LightGreen;
        }
        else
        {
            color = Color.White;
        }

        sprite.Draw(gameTime, spriteBatch, Position, flip, color);
    }
}

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rubaska.Core.Abilities;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;
using Rubaska.Core.Inputs;
using Rubaska.Core.Items;
using Rubaska.Core.Physics;
using Rubaska.Core.Rendering;

namespace Rubaska.Core;

class Player : ICollisionBody
{
    private const float GamePadDeadZoneSquared = 0.25f;

    private readonly ContentManager content;
    private readonly IAudioService audio;
    private BakedCharacterSet model;

    private string currentClip = "Idle";
    private int frameIndex;
    private float clipTime;
    private bool isClipFinished;
    private Vector2 facing = -Vector2.UnitX;

    private float footstepTimer;

    private bool isAlive;
    public bool IsAlive => isAlive;
    public bool IsDeathAnimationFinished => !isAlive && isClipFinished;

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
            Vector2 origin = model.Origin;
            int left = (int)Math.Round(Position.X - origin.X) + localBounds.X;
            int top = (int)Math.Round(Position.Y - origin.Y) + localBounds.Y;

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

    public Player(ContentManager content, Vector2 position, CharacterConfig character, BakedCharacterSet model, IAudioService audio)
    {
        this.content = content;
        this.audio = audio;
        Character = character;
        this.model = model;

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

    public void ReloadModel(BakedCharacterSet newModel)
    {
        model = newModel;
        LoadContentBounds();
    }

    private void LoadContentBounds()
    {
        int frameSize = (int)model.WorldFrameSize;
        int width = (int)(frameSize * 0.36f);
        int left = (frameSize - width) / 2;
        int height = (int)(frameSize * 0.74f);
        int top = frameSize - height;
        localBounds = new Rectangle(left, top, width, height);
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
        LoadContentBounds();
    }

    public void Reset(Vector2 position)
    {
        Position = position;
        Velocity = Vector2.Zero;
        Stats.CopyFrom(Character.Stats);
        SpeedModifiers.Clear();
        Dash.Reset();
        Item = null;
        lastMoveDirection = -Vector2.UnitX;
        facing = lastMoveDirection;
        Health = MaxHealth;
        Level = 1;
        Experience = 0f;
        footstepTimer = 0f;
        isAlive = true;
        PlayClip("Idle");
    }

    public void Update(GameTime gameTime, InputState inputState, ArenaCamera camera)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (!IsAlive)
        {
            movement = Vector2.Zero;
            Velocity = Vector2.Zero;
            AdvanceAnimation(elapsed);
            return;
        }

        HandleInput(inputState, camera);

        if (inputState.IsDashPressed()
            && Dash.TryStart(movement.LengthSquared() > 0.0001f ? movement : lastMoveDirection, Stats))
        {
            audio?.PlayCue("dash", pitch: (float)(Random.Shared.NextDouble() * 0.12 - 0.06));
        }

        Move(elapsed);
        AdvanceAnimation(elapsed);
    }

    public void SetAimDirection(Vector2 aimDirection)
    {
        if (Velocity.LengthSquared() < 0.1f && aimDirection.LengthSquared() > 0.01f)
            facing = Vector2.Normalize(aimDirection);
    }

    private void PlayClip(string clip)
    {
        if (currentClip == clip)
            return;

        currentClip = clip;
        frameIndex = 0;
        clipTime = 0f;
        isClipFinished = false;
    }

    private void AdvanceAnimation(float elapsed)
    {
        clipTime += elapsed;
        float frameTime = model.GetFrameTime(currentClip);
        int frameCount = model.GetFrameCount(currentClip);

        while (clipTime >= frameTime)
        {
            clipTime -= frameTime;
            if (frameIndex < frameCount - 1)
            {
                frameIndex++;
            }
            else if (model.IsLooping(currentClip))
            {
                frameIndex = 0;
            }
            else
            {
                isClipFinished = true;
            }
        }
    }

    private void HandleInput(InputState inputState, ArenaCamera camera)
    {
        Vector2 screenMovement = Vector2.Zero;

        GamePadState gamePad = inputState.CurrentGamePadStates[0];
        if (gamePad.IsConnected)
        {
            screenMovement = new Vector2(gamePad.ThumbSticks.Left.X, -gamePad.ThumbSticks.Left.Y);

            if (screenMovement.LengthSquared() < GamePadDeadZoneSquared)
                screenMovement = Vector2.Zero;
        }

        KeyboardState keyboard = inputState.CurrentKeyboardStates[0];

        if (keyboard.IsKeyDown(InputBindings.Get(InputAction.MoveLeft)) || keyboard.IsKeyDown(Keys.Left) || gamePad.IsButtonDown(Buttons.DPadLeft))
            screenMovement.X = -1.0f;
        if (keyboard.IsKeyDown(InputBindings.Get(InputAction.MoveRight)) || keyboard.IsKeyDown(Keys.Right) || gamePad.IsButtonDown(Buttons.DPadRight))
            screenMovement.X = 1.0f;
        if (keyboard.IsKeyDown(InputBindings.Get(InputAction.MoveUp)) || keyboard.IsKeyDown(Keys.Up) || gamePad.IsButtonDown(Buttons.DPadUp))
            screenMovement.Y = -1.0f;
        if (keyboard.IsKeyDown(InputBindings.Get(InputAction.MoveDown)) || keyboard.IsKeyDown(Keys.Down) || gamePad.IsButtonDown(Buttons.DPadDown))
            screenMovement.Y = 1.0f;

        movement = camera.ScreenToGroundDirection(screenMovement);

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
        {
            facing = Vector2.Normalize(Velocity);
            PlayClip("Run");
            UpdateFootsteps(elapsed);
        }
        else
        {
            footstepTimer = 0.12f;
            PlayClip("Idle");
        }
    }

    private void UpdateFootsteps(float elapsed)
    {
        if (Dash.IsDashing)
            return;

        footstepTimer -= elapsed;
        if (footstepTimer > 0f)
            return;

        footstepTimer = 0.32f;
        audio?.PlayCue("footstep", gain: 0.55f, pitch: (float)(Random.Shared.NextDouble() * 0.16 - 0.08));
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
        {
            audio?.PlayCue("shieldBlock", gain: 0.8f);
            return;
        }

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
        PlayClip("Die");
        EventBus.Raise(new PlayerDied());
    }

    internal void PowerUp()
    {
        powerUpTime = GameConfig.Player.MaxPowerUpTime;
        audio?.PlayCue("playerPowerUp");
    }

    public void Draw(GameTime gameTime, BillboardRenderer renderer, ArenaCamera camera, ArenaLighting lighting)
    {
        Color color;
        if (!isAlive)
        {
            color = Color.White;
        }
        else if (IsPoweredUp)
        {
            float t = ((float)gameTime.TotalGameTime.TotalSeconds + powerUpTime / GameConfig.Player.MaxPowerUpTime) * 20.0f;
            int colorIndex = (int)t % poweredUpColors.Length;
            color = poweredUpColors[colorIndex];
            lighting.SubmitPointLight(Position, 24f, color, 90f, 0.8f);
        }
        else if (DebugInvulnerable)
        {
            color = Color.LightGreen;
        }
        else
        {
            color = Color.White;
        }

        int direction = model.GetDirectionIndex(facing, camera);
        Rectangle frame = model.GetFrame(currentClip, frameIndex, direction);
        renderer.DrawUnit(camera, model.Atlas, frame, Position, 0f, model.WorldFrameSize, model.WorldFrameSize, color);
    }
}

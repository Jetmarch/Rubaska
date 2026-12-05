using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;

namespace Rubaska.Core;

class Enemy
{
    private readonly ContentManager content;

    private Animation runAnimation;
    private Animation dieAnimation;

    private SpriteEffects flip = SpriteEffects.None;
    private AnimationPlayer sprite;

    private SoundEffect killedSound;

    private bool isAlive;
    public bool IsAlive => isAlive;

    public bool IsRemovable => !isAlive && sprite.FrameIndex >= dieAnimation.FrameCount - 1;

    public Vector2 Position { get; set; }

    public Vector2 Velocity { get; private set; }

    public float Health { get; private set; }
    public float XpReward => EnemyConstants.XpReward;

    private float damageCooldown;
    private float hitFlashTime;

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

    public Enemy(ContentManager content, Vector2 position)
    {
        this.content = content;

        LoadContent();

        Reset(position);
    }

    private void LoadContent()
    {
        runAnimation = new Animation(content.Load<Texture2D>("Sprites/MonsterA/Run"), 0.1f, true);
        dieAnimation = new Animation(content.Load<Texture2D>("Sprites/MonsterA/Die"), 0.08f, false);

        int width = (int)(runAnimation.FrameWidth * 0.4);
        int left = (runAnimation.FrameWidth - width) / 2;
        int height = (int)(runAnimation.FrameHeight * 0.8);
        int top = runAnimation.FrameHeight - height;
        localBounds = new Rectangle(left, top, width, height);

        killedSound = content.Load<SoundEffect>("Sounds/MonsterKilled");
    }

    public void Reset(Vector2 position)
    {
        Position = position;
        Velocity = Vector2.Zero;
        Health = EnemyConstants.MaxHealth;
        isAlive = true;
        damageCooldown = 0f;
        hitFlashTime = 0f;
        sprite.PlayAnimation(runAnimation);
    }

    public void Update(GameTime gameTime, Player player, IReadOnlyList<Enemy> enemies)
    {
        if (!IsAlive)
            return;

        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        Move(player, enemies, elapsed);
        UpdateContactDamage(player);

        if (damageCooldown > 0f)
            damageCooldown -= elapsed;
        if (hitFlashTime > 0f)
            hitFlashTime -= elapsed;
    }

    private void Move(Player player, IReadOnlyList<Enemy> enemies, float elapsed)
    {
        Vector2 toPlayer = player.Position - Position;
        Vector2 direction = toPlayer.LengthSquared() > 0.0001f ? Vector2.Normalize(toPlayer) : Vector2.Zero;

        Velocity = direction * EnemyConstants.Speed + ComputeSeparation(enemies) * EnemyConstants.SeparationSpeed;
        Position += Velocity * elapsed;

        sprite.PlayAnimation(runAnimation);
    }

    private Vector2 ComputeSeparation(IReadOnlyList<Enemy> enemies)
    {
        Vector2 separation = Vector2.Zero;

        foreach (Enemy other in enemies)
        {
            if (other == this || !other.IsAlive)
                continue;

            Vector2 offset = Position - other.Position;
            float distance = offset.Length();

            if (distance > 0.001f && distance < EnemyConstants.SeparationRadius)
                separation += Vector2.Normalize(offset) * (1f - distance / EnemyConstants.SeparationRadius);
        }

        return separation;
    }

    private void UpdateContactDamage(Player player)
    {
        if (damageCooldown > 0f || !player.IsAlive)
            return;

        if (BoundingRectangle.Intersects(player.BoundingRectangle))
        {
            player.TakeDamage(EnemyConstants.ContactDamage);
            damageCooldown = EnemyConstants.DamageInterval;
        }
    }

    public void TakeDamage(float damage)
    {
        if (!IsAlive)
            return;

        Health -= damage;
        if (Health <= 0)
        {
            Health = 0;
            OnKilled();
        }
        else
        {
            hitFlashTime = EnemyConstants.HitFlashTime;
        }
    }

    private void OnKilled()
    {
        isAlive = false;
        hitFlashTime = 0f;
        killedSound.Play();
        sprite.PlayAnimation(dieAnimation);
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (Velocity.X > 0)
            flip = SpriteEffects.FlipHorizontally;
        else if (Velocity.X < 0)
            flip = SpriteEffects.None;

        Color color = hitFlashTime > 0 ? Color.Red : Color.White;

        sprite.Draw(gameTime, spriteBatch, Position, flip, color);
    }
}

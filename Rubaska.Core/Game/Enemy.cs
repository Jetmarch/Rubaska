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
    private readonly EnemyConfig config;

    private Animation runAnimation;
    private Animation dieAnimation;

    private SpriteEffects flip = SpriteEffects.None;
    private Vector2 heading;
    private AnimationPlayer sprite;

    private SoundEffect killedSound;

    private bool isAlive;
    public bool IsAlive => isAlive;

    public event EventHandler Killed;

    public bool IsRemovable => !isAlive && sprite.FrameIndex >= dieAnimation.FrameCount - 1;

    public Vector2 Position { get; set; }

    public Vector2 Velocity { get; private set; }

    public Vector2 Heading => heading;

    public float Health { get; private set; }
    public float XpReward => config.XpReward;
    public float SeparationRadius => config.SeparationRadius;
    public float AttackConeHalfAngle => config.AttackConeHalfAngle;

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

    public bool IntersectsCircle(Vector2 center, float radius)
    {
        Rectangle bounds = BoundingRectangle;

        float closestX = MathHelper.Clamp(center.X, bounds.Left, bounds.Right);
        float closestY = MathHelper.Clamp(center.Y, bounds.Top, bounds.Bottom);
        float dx = center.X - closestX;
        float dy = center.Y - closestY;

        return dx * dx + dy * dy <= radius * radius;
    }

    // TODO: Add direction and rotation speed
    // By default enemy tries to rotate to the player

    public Enemy(ContentManager content, Vector2 position, EnemyConfig config)
    {
        this.content = content;
        this.config = config;

        LoadContent();

        Reset(position);
    }

    private void LoadContent()
    {
        runAnimation = new Animation(content.Load<Texture2D>(config.SpriteFolder + "/Run"), 0.1f, true);
        dieAnimation = new Animation(content.Load<Texture2D>(config.SpriteFolder + "/Die"), 0.08f, false);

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
        heading = Vector2.Zero;
        Health = config.MaxHealth;
        isAlive = true;
        damageCooldown = 0f;
        hitFlashTime = 0f;
        sprite.PlayAnimation(runAnimation);
    }

    public void Update(GameTime gameTime, Player player, Vector2 pathDirection, IReadOnlyList<Enemy> neighbors, UpgradeManager upgrades)
    {
        if (!IsAlive)
            return;

        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        Move(player, pathDirection, neighbors, upgrades, elapsed);
        UpdateContactDamage(player, upgrades);

        if (damageCooldown > 0f)
            damageCooldown -= elapsed;
        if (hitFlashTime > 0f)
            hitFlashTime -= elapsed;
    }

    private void Move(Player player, Vector2 pathDirection, IReadOnlyList<Enemy> neighbors, UpgradeManager upgrades, float elapsed)
    {
        Vector2 desiredDirection = pathDirection;

        if (desiredDirection == Vector2.Zero)
        {
            Vector2 toPlayer = player.Position - Position;
            desiredDirection = toPlayer.LengthSquared() > 0.0001f ? Vector2.Normalize(toPlayer) : Vector2.Zero;
        }

        if (heading == Vector2.Zero)
            heading = desiredDirection != Vector2.Zero ? desiredDirection : Vector2.UnitX;

        if (desiredDirection != Vector2.Zero)
            heading = RotateToward(heading, desiredDirection, config.TurnSpeed * elapsed);

        Velocity = heading * config.Speed * upgrades.EnemySpeedMultiplier + ComputeSeparation(neighbors) * config.SeparationSpeed;
        Position += Velocity * elapsed;

        sprite.PlayAnimation(runAnimation);
    }

    private static Vector2 RotateToward(Vector2 current, Vector2 target, float maxRadians)
    {
        float currentAngle = MathF.Atan2(current.Y, current.X);
        float targetAngle = MathF.Atan2(target.Y, target.X);
        float difference = MathHelper.WrapAngle(targetAngle - currentAngle);

        if (MathF.Abs(difference) <= maxRadians)
            return target;

        float angle = currentAngle + Math.Sign(difference) * maxRadians;
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    }

    private Vector2 ComputeSeparation(IReadOnlyList<Enemy> neighbors)
    {
        Vector2 separation = Vector2.Zero;

        foreach (Enemy other in neighbors)
        {
            if (other == this || !other.IsAlive)
                continue;

            Vector2 offset = Position - other.Position;
            float distance = offset.Length();

            if (distance > 0.001f && distance < config.SeparationRadius)
                separation += Vector2.Normalize(offset) * (1f - distance / config.SeparationRadius);
        }

        return separation;
    }

    private void UpdateContactDamage(Player player, UpgradeManager upgrades)
    {
        if (damageCooldown > 0f || !player.IsAlive)
            return;

        if (!BoundingRectangle.Intersects(player.BoundingRectangle))
            return;

        if (!IsInAttackCone(player.Position))
            return;

        player.TakeDamage(config.ContactDamage * upgrades.EnemyDamageMultiplier);
        damageCooldown = config.DamageInterval;
    }

    private bool IsInAttackCone(Vector2 targetPosition)
    {
        Vector2 toTarget = targetPosition - Position;

        if (toTarget.LengthSquared() < 0.0001f)
            return true;

        float angleToTarget = MathF.Atan2(toTarget.Y, toTarget.X);
        float headingAngle = MathF.Atan2(heading.Y, heading.X);

        return MathF.Abs(MathHelper.WrapAngle(angleToTarget - headingAngle)) <= config.AttackConeHalfAngle;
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
            hitFlashTime = config.HitFlashTime;
        }
    }

    private void OnKilled()
    {
        isAlive = false;
        hitFlashTime = 0f;
        killedSound.Play();
        sprite.PlayAnimation(dieAnimation);
        Killed?.Invoke(this, EventArgs.Empty);
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (heading.X > 0)
            flip = SpriteEffects.FlipHorizontally;
        else if (heading.X < 0)
            flip = SpriteEffects.None;

        Color color = hitFlashTime > 0 ? Color.Red : Color.White;

        sprite.Draw(gameTime, spriteBatch, Position, flip, color);
    }
}

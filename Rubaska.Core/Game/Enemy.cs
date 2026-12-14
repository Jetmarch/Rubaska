using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;
using Rubaska.Core.Enemies;
using Rubaska.Core.Physics;

namespace Rubaska.Core;

/// <summary>
/// An enemy. Movement and attack are delegated to behavior objects composed
/// at spawn from the type's config ("movement" / "attack" keys, see
/// <see cref="EnemyBehaviorRegistry"/>); this class keeps the shared state:
/// health, animations, bounds and hit flash. Death is announced through an
/// <see cref="EnemyKilled"/> event on the <see cref="EventBus"/>. Pooled:
/// <see cref="Reset"/> re-initializes an instance for a (possibly different)
/// enemy type.
/// </summary>
class Enemy : ICollisionBody
{
    private readonly ContentManager content;

    private Animation idleAnimation;
    private Animation runAnimation;
    private Animation dieAnimation;
    private string loadedSpriteFolder;

    private SpriteEffects flip = SpriteEffects.None;
    private AnimationPlayer sprite;

    private SoundEffect killedSound;

    private IEnemyMovement movement;
    private IEnemyAttack attack;

    private bool isAlive;
    public bool IsAlive => isAlive;

    public bool IsRemovable => !isAlive && sprite.FrameIndex >= dieAnimation.FrameCount - 1;

    public EnemyConfig Config { get; private set; }

    public Vector2 Position { get; set; }

    public Vector2 Velocity { get; internal set; }

    public Vector2 Heading { get; internal set; }

    /// <summary>
    /// Visual-only vertical offset (e.g. the arc of a jump). Does not affect
    /// the gameplay position or collisions.
    /// </summary>
    public float VisualYOffset { get; internal set; }

    public float Health { get; private set; }
    public float Mass => Config.Mass;
    public float XpReward => Config.XpReward;
    public float SeparationRadius => Config.SeparationRadius;
    public float AttackConeHalfAngle => Config.AttackConeHalfAngle;

    private float hitFlashTime;

    private Vector2 knockbackVelocity;
    private float knockbackTimeRemaining;
    private float knockbackDuration;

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
        return Collision2D.IntersectsCircle(BoundingRectangle, center, radius);
    }

    public Enemy(ContentManager content)
    {
        this.content = content;

        killedSound = content.Load<SoundEffect>("Sounds/MonsterKilled");
    }

    private void LoadContent(string spriteFolder)
    {
        idleAnimation = new Animation(content.Load<Texture2D>(spriteFolder + "/Idle"), 0.6f, true);
        runAnimation = new Animation(content.Load<Texture2D>(spriteFolder + "/Run"), 0.1f, true);
        dieAnimation = new Animation(content.Load<Texture2D>(spriteFolder + "/Die"), 0.08f, false);

        int width = (int)(runAnimation.FrameWidth * 0.4);
        int left = (runAnimation.FrameWidth - width) / 2;
        int height = (int)(runAnimation.FrameHeight * 0.8);
        int top = runAnimation.FrameHeight - height;
        localBounds = new Rectangle(left, top, width, height);

        loadedSpriteFolder = spriteFolder;
    }

    public void Reset(Vector2 position, EnemyConfig config, EnemyContext context)
    {
        Config = config;

        if (config.SpriteFolder != loadedSpriteFolder)
            LoadContent(config.SpriteFolder);

        Position = position;
        Velocity = Vector2.Zero;
        Heading = Vector2.Zero;
        VisualYOffset = 0f;
        Health = config.MaxHealth;
        isAlive = true;
        hitFlashTime = 0f;
        knockbackVelocity = Vector2.Zero;
        knockbackTimeRemaining = 0f;
        knockbackDuration = 0f;
        sprite.PlayAnimation(runAnimation);

        movement = EnemyBehaviorRegistry.CreateMovement(config.Movement);
        attack = EnemyBehaviorRegistry.CreateAttack(config.Attack);

        context.Enemy = this;
        movement.Reset(context);
        attack.Reset(context);
    }

    public void Update(EnemyContext context)
    {
        if (!IsAlive)
            return;

        movement.Update(context);
        attack.Update(context);

        UpdateKnockback(context.Elapsed);

        if (hitFlashTime > 0f)
            hitFlashTime -= context.Elapsed;
    }

    /// <summary>
    /// Applies an external push impulse (e.g. the shield bash). The knockback
    /// slides the enemy after its movement behavior and fades linearly to zero.
    /// A weaker impulse does not override a stronger active one.
    /// </summary>
    public void ApplyKnockback(Vector2 direction, float speed, float duration)
    {
        if (!IsAlive || speed <= 0f || direction.LengthSquared() < 0.0001f)
            return;

        if (knockbackTimeRemaining > 0f && knockbackVelocity.LengthSquared() > speed * speed)
            return;

        knockbackVelocity = Vector2.Normalize(direction) * speed;
        knockbackDuration = Math.Max(0.01f, duration);
        knockbackTimeRemaining = knockbackDuration;
    }

    private void UpdateKnockback(float elapsed)
    {
        if (knockbackTimeRemaining <= 0f)
            return;

        float previous = knockbackTimeRemaining;
        knockbackTimeRemaining = Math.Max(0f, knockbackTimeRemaining - elapsed);
        float fade = (previous + knockbackTimeRemaining) * 0.5f / knockbackDuration;
        Vector2 impulseVelocity = knockbackVelocity * fade;
        Position += impulseVelocity * elapsed;
        Velocity += impulseVelocity;

        if (knockbackTimeRemaining <= 0f)
            knockbackVelocity = Vector2.Zero;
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
            hitFlashTime = Config.HitFlashTime;
            movement.OnDamaged();
        }
    }

    private void OnKilled()
    {
        isAlive = false;
        hitFlashTime = 0f;
        VisualYOffset = 0f;
        killedSound.Play();
        sprite.PlayAnimation(dieAnimation);
        EventBus.Raise(new EnemyKilled(Position, XpReward));
    }

    internal void PlayRunAnimation()
    {
        sprite.PlayAnimation(runAnimation);
    }

    internal void PlayIdleAnimation()
    {
        sprite.PlayAnimation(idleAnimation);
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (Heading.X > 0)
            flip = SpriteEffects.FlipHorizontally;
        else if (Heading.X < 0)
            flip = SpriteEffects.None;

        Color color = hitFlashTime > 0 ? Color.Red : Color.White;

        sprite.Draw(gameTime, spriteBatch, Position + new Vector2(0f, VisualYOffset), flip, color);
    }
}

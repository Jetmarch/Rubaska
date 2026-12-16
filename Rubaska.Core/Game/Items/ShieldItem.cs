using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Audio;
using Rubaska.Core.Config;
using Rubaska.Core.Rendering;

namespace Rubaska.Core.Items;

/// <summary>
/// Active item: while the item input is held, raises a shield cone facing the
/// aim direction. Damage from sources inside the cone — enemy contact attacks
/// and enemy projectiles — is blocked, and the active weapon is suppressed.
/// Pressing attack while raised pushes enemies in the cone away; each pushed
/// enemy chains the impulse to neighbors standing behind it.
/// </summary>
class ShieldItem : Item
{
    private const float PushVisualDuration = 0.18f;
    private const float ChainMinAlignment = 0.5f;
    private const float QueryPadding = 32f;

    private Player player;
    private Vector2 aimDirection = Vector2.UnitX;
    private bool isRaised;
    private ISynthVoice loopVoice;

    private float cooldownRemaining;
    private float cooldownDuration;
    private float pushVisualRemaining;
    private Vector2 pushDirection = Vector2.UnitX;
    private float pushRange;

    private readonly List<Enemy> queryBuffer = new List<Enemy>();
    private readonly List<Enemy> chainBuffer = new List<Enemy>();
    private readonly Queue<ChainLink> chainQueue = new Queue<ChainLink>();
    private readonly HashSet<Enemy> chainedEnemies = new HashSet<Enemy>();

    private readonly struct ChainLink
    {
        public readonly Enemy Enemy;
        public readonly Vector2 Direction;
        public readonly float Speed;
        public readonly float ChainScale;

        public ChainLink(Enemy enemy, Vector2 direction, float speed, float chainScale)
        {
            Enemy = enemy;
            Direction = direction;
            Speed = speed;
            ChainScale = chainScale;
        }
    }

    public ShieldItem(string type, ItemConfig config) : base(type, config)
    {
    }

    public override bool IsEngaged => isRaised;

    public override bool SuppressesWeaponAttack => isRaised;

    public override float CooldownRatio => cooldownDuration > 0f
        ? MathHelper.Clamp(cooldownRemaining / cooldownDuration, 0f, 1f)
        : 0f;

    public override void OnEquipped(Player equippedPlayer)
    {
        player = equippedPlayer;
    }

    public override void OnUnequipped(Player equippedPlayer)
    {
        player = null;
        isRaised = false;
        pushVisualRemaining = 0f;
        loopVoice?.Stop(0.05f);
        loopVoice = null;
    }

    public override void Update(GameTime gameTime, ItemContext context)
    {
        player = context.Player;

        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (cooldownRemaining > 0f)
            cooldownRemaining = Math.Max(0f, cooldownRemaining - elapsed);
        if (pushVisualRemaining > 0f)
            pushVisualRemaining = Math.Max(0f, pushVisualRemaining - elapsed);

        aimDirection = context.Input.AimDirection;
        if (aimDirection.LengthSquared() < 0.0001f)
            aimDirection = Vector2.UnitX;
        else
            aimDirection.Normalize();

        bool wasRaised = isRaised;
        isRaised = context.Input.UseItemHeld && context.Player.IsAlive;

        if (isRaised && !wasRaised)
        {
            context.Audio?.PlayCue("shieldRaise");
            loopVoice = context.Audio?.PlaySynth("shieldLoop");
        }
        else if (!isRaised && wasRaised)
        {
            loopVoice?.Stop(0.08f);
            loopVoice = null;
        }

        if (isRaised && context.Input.AttackPressed && cooldownRemaining <= 0f)
        {
            context.Audio?.PlayCue("shieldPush");
            Push(context);
        }
    }

    public override bool BlocksDamageFrom(Vector2 sourcePosition)
    {
        if (!isRaised || player == null)
            return false;

        float cosHalfAngle = MathF.Cos(config.ConeAngle * 0.5f);
        return Collision2D.IsPointInCone(player.Position, aimDirection, config.Radius, cosHalfAngle, sourcePosition);
    }

    private void Push(ItemContext context)
    {
        cooldownDuration = Math.Max(0.01f, config.PushCooldown * player.Stats.ShieldCooldownMultiplier);
        cooldownRemaining = cooldownDuration;
        pushVisualRemaining = PushVisualDuration;
        pushDirection = aimDirection;
        pushRange = config.Radius;

        if (context.Grid == null || config.PushForce <= 0f || player.Stats.ShieldPushMultiplier <= 0f)
            return;

        float cosHalfAngle = MathF.Cos(config.ConeAngle * 0.5f);
        context.Grid.GetEnemiesNear(player.Position, config.Radius + QueryPadding, queryBuffer);

        chainedEnemies.Clear();
        chainQueue.Clear();

        foreach (Enemy enemy in queryBuffer)
        {
            if (!enemy.IsAlive)
                continue;
            if (!Collision2D.IsPointInCone(player.Position, aimDirection, config.Radius, cosHalfAngle, enemy.Position))
                continue;

            Vector2 offset = enemy.Position - player.Position;
            Vector2 direction = offset.LengthSquared() > 0.0001f ? Vector2.Normalize(offset) : aimDirection;
            float speed = ComputePushSpeed(enemy.Mass, 1f);

            chainedEnemies.Add(enemy);
            chainQueue.Enqueue(new ChainLink(enemy, direction, speed, 1f));
        }

        while (chainQueue.Count > 0)
        {
            ChainLink link = chainQueue.Dequeue();
            link.Enemy.ApplyKnockback(link.Direction, link.Speed, config.PushDuration);

            float nextScale = link.ChainScale * config.PushChainFalloff;
            if (nextScale <= 0.01f || config.PushChainRadius <= 0f)
                continue;

            context.Grid.GetEnemiesNear(link.Enemy.Position, config.PushChainRadius, chainBuffer);
            foreach (Enemy neighbor in chainBuffer)
            {
                if (!neighbor.IsAlive || chainedEnemies.Contains(neighbor))
                    continue;

                Vector2 offset = neighbor.Position - link.Enemy.Position;
                float distance = offset.Length();
                if (distance > config.PushChainRadius)
                    continue;

                Vector2 direction = distance > 0.001f ? offset / distance : link.Direction;
                if (Vector2.Dot(direction, link.Direction) < ChainMinAlignment)
                    continue;

                float speed = ComputePushSpeed(neighbor.Mass, nextScale);
                chainedEnemies.Add(neighbor);
                chainQueue.Enqueue(new ChainLink(neighbor, direction, speed, nextScale));
            }
        }
    }

    private float ComputePushSpeed(float enemyMass, float chainScale)
    {
        float referenceMass = MathF.Max(1f, config.PushMassReference);
        float massFactor = referenceMass / MathF.Max(1f, enemyMass);
        return config.PushForce * player.Stats.ShieldPushMultiplier * massFactor * chainScale;
    }

    public override void DrawUnder(GameTime gameTime, BillboardRenderer renderer, ArenaCamera camera, Texture2D circleTexture)
    {
        if (player == null || (!isRaised && pushVisualRemaining <= 0f))
            return;

        float baseAngle = MathF.Atan2(aimDirection.Y, aimDirection.X);
        float halfAngle = config.ConeAngle * 0.5f;
        int segments = Math.Max(5, (int)MathF.Ceiling(MathHelper.ToDegrees(config.ConeAngle) / 10f));

        if (isRaised)
        {
            for (int ring = 0; ring < 2; ring++)
            {
                float radiusFraction = ring == 0 ? 0.55f : 0.95f;
                float blobSize = config.Radius * (ring == 0 ? 0.5f : 0.35f);

                for (int i = 0; i <= segments; i++)
                {
                    float t = i / (float)segments;
                    float angle = baseAngle - halfAngle + config.ConeAngle * t;
                    Vector2 position = player.Position
                        + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (config.Radius * radiusFraction);
                    float edge = MathHelper.Clamp(1f - MathF.Abs(t - 0.5f) * 1.5f, 0f, 1f);

                    renderer.DrawGroundDecal(circleTexture, null, position, 1.5f, blobSize, blobSize * 0.5f,
                        angle, config.TintColor * (0.22f + 0.2f * edge), additive: true);
                }
            }
        }

        if (pushVisualRemaining > 0f)
            DrawPushWave(renderer, circleTexture);
    }

    private void DrawPushWave(BillboardRenderer renderer, Texture2D circleTexture)
    {
        float progress = 1f - pushVisualRemaining / PushVisualDuration;
        float fade = 1f - progress;
        float baseAngle = MathF.Atan2(pushDirection.Y, pushDirection.X);
        float halfAngle = config.ConeAngle * 0.5f;
        int segments = Math.Max(5, (int)MathF.Ceiling(MathHelper.ToDegrees(config.ConeAngle) / 8f));
        float radius = pushRange * (0.7f + 0.5f * progress);
        float blobSize = pushRange * 0.4f;

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float angle = baseAngle - halfAngle + config.ConeAngle * t;
            Vector2 position = player.Position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
            float edge = MathHelper.Clamp(1f - MathF.Abs(t - 0.5f) * 1.5f, 0f, 1f);

            renderer.DrawGroundDecal(circleTexture, null, position, 2f, blobSize, blobSize * 0.5f,
                angle, config.TintColor * (fade * (0.35f + 0.45f * edge)), additive: true);
        }
    }
}

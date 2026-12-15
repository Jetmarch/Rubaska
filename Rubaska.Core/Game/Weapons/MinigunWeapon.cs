using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;

namespace Rubaska.Core.Weapons;

/// <summary>
/// Manually aimed minigun that fires a rapid stream of thin hitscan tracer
/// beams. Each beam stops at the first enemy hit unless pierce upgrades are
/// stacked. Shares the spin-up ramp and movement slows via <see cref="SpinUpWeapon"/>.
/// </summary>
class MinigunWeapon : SpinUpWeapon
{
    private const float MuzzleOffset = 22f;
    private const int MaxTracers = 32;
    private const int MaxPierceHits = 16;
    private static readonly float DefaultSpreadPerExtraShot = MathHelper.ToRadians(6f);

    private struct Tracer
    {
        public Vector2 Start;
        public Vector2 End;
        public float Width;
        public float Age;
        public bool Active;
    }

    private readonly Tracer[] tracers = new Tracer[MaxTracers];
    private readonly List<Enemy> hitBuffer = new List<Enemy>();
    private int nextTracer;
    private float fireCooldownRemaining;
    private float visualTime;

    private Player player;
    private Vector2 aimDirection = Vector2.UnitX;

    public MinigunWeapon(string type, WeaponConfig config) : base(type, config)
    {
    }

    public override void OnEquipped(Player player)
    {
        base.OnEquipped(player);
        this.player = player;
    }

    public override void OnUnequipped(Player player)
    {
        base.OnUnequipped(player);
        if (ReferenceEquals(this.player, player))
            this.player = null;
    }

    protected override void OnSpinUpdate(GameTime gameTime, WeaponContext context, float elapsed, float cooldownMultiplier)
    {
        visualTime += elapsed;
        UpdateAim(context, elapsed);

        for (int i = 0; i < tracers.Length; i++)
        {
            if (tracers[i].Active)
            {
                tracers[i].Age += elapsed;
                if (tracers[i].Age >= TracerLifetime)
                    tracers[i].Active = false;
            }
        }

        fireCooldownRemaining = Math.Max(0f, fireCooldownRemaining - elapsed);
        if (!TriggerHeld || !IsFullySpunUp || fireCooldownRemaining > 0f)
            return;

        fireCooldownRemaining = Math.Max(0.01f, config.Cooldown * cooldownMultiplier);
        FireBurst(context);
    }

    private static float TracerLifetime => 0.11f;

    private void UpdateAim(WeaponContext context, float elapsed)
    {
        aimDirection = TrackAim(aimDirection, context, elapsed);
    }

    private void FireBurst(WeaponContext context)
    {
        PlayerStats stats = context.Player.Stats;
        float damage = config.Damage * stats.DamageMultiplier * Stats.DamageMultiplier;
        float range = Math.Max(16f, config.Radius * stats.AreaMultiplier * Stats.AreaMultiplier);
        float beamWidth = Math.Max(1f, config.BeamWidth * stats.AreaMultiplier * Stats.AreaMultiplier);
        int pierce = Math.Min(MaxPierceHits - 1, Math.Max(0, config.Pierce + Stats.PierceBonus));

        int count = Math.Max(1, config.ProjectileCount + stats.ProjectileCountBonus + Stats.ProjectileCountBonus);
        float fanSpread = DefaultSpreadPerExtraShot * (count - 1);

        for (int i = 0; i < count; i++)
        {
            float jitter = ((float)context.Random.NextDouble() - 0.5f) * config.Spread;
            float fanOffset = count > 1 ? (i / (float)(count - 1) - 0.5f) * fanSpread : 0f;
            Vector2 direction = Rotate(aimDirection, jitter + fanOffset);
            FireBeam(context, direction, range, beamWidth, damage, pierce);
        }
    }

    private void FireBeam(WeaponContext context, Vector2 direction, float range, float beamWidth, float damage, int pierce)
    {
        Vector2 origin = context.Player.Position;
        Vector2 end = origin + direction * range;
        Vector2 midpoint = (origin + end) * 0.5f;
        float queryRadius = range * 0.5f + beamWidth + QueryPadding;
        float halfWidth = beamWidth * 0.5f;

        context.Grid.GetEnemiesNear(midpoint, queryRadius, context.QueryBuffer);

        hitBuffer.Clear();
        int hitsLeft = pierce + 1;
        float firstHitDistance = range;

        while (hitsLeft > 0)
        {
            Enemy closest = null;
            float closestDistance = float.MaxValue;

            foreach (Enemy enemy in context.QueryBuffer)
            {
                if (!enemy.IsAlive || hitBuffer.Contains(enemy))
                    continue;
                if (!Collision2D.IntersectsSegment(enemy.BoundingRectangle, origin, end, halfWidth))
                    continue;

                float distance = Vector2.Dot(enemy.Position - origin, direction);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = enemy;
                }
            }

            if (closest == null)
                break;

            if (hitsLeft == pierce + 1)
                firstHitDistance = MathHelper.Clamp(closestDistance, 0f, range);

            closest.TakeDamage(CreateDamageInfo(damage, direction, origin, context.EffectModifiers), context.Grid, context.ChainBuffer);
            hitBuffer.Add(closest);
            hitsLeft--;
        }

        SpawnTracer(origin, origin + direction * firstHitDistance, beamWidth);
    }

    private void SpawnTracer(Vector2 start, Vector2 end, float width)
    {
        tracers[nextTracer] = new Tracer
        {
            Start = start,
            End = end,
            Width = width,
            Age = 0f,
            Active = true,
        };
        nextTracer = (nextTracer + 1) % tracers.Length;
    }

    public override void DrawOver(GameTime gameTime, SpriteBatch spriteBatch, Texture2D circleTexture)
    {
        if (player == null || !player.IsAlive)
            return;

        Vector2 origin = new Vector2(circleTexture.Width / 2f);
        float angle = MathF.Atan2(aimDirection.Y, aimDirection.X);
        float jitter = MathF.Sin(visualTime * 53f) * 0.5f + MathF.Sin(visualTime * 91f) * 0.5f;
        Vector2 muzzle = player.Position + aimDirection * MuzzleOffset;

        if (TriggerHeld && IsFullySpunUp)
        {
            float flashSize = 12f + jitter * 4f;
            spriteBatch.Draw(circleTexture, muzzle, null, config.TintColor * 0.8f,
                angle, origin, flashSize / circleTexture.Width, SpriteEffects.None, 0f);
        }
        else if (SpinUp > 0f)
        {
            float chargeSize = 4f + 16f * SpinUp;
            spriteBatch.Draw(circleTexture, muzzle, null, config.TintColor * (0.3f + 0.45f * SpinUp),
                angle, origin, chargeSize / circleTexture.Width, SpriteEffects.None, 0f);
        }

        float travelTime = TracerLifetime * 0.7f;
        for (int i = 0; i < tracers.Length; i++)
        {
            if (!tracers[i].Active)
                continue;

            Tracer tracer = tracers[i];
            float fade = 1f - tracer.Age / TracerLifetime;
            float headT = MathHelper.Clamp(tracer.Age / travelTime, 0f, 1f);
            float tailT = MathHelper.Clamp((tracer.Age - TracerLifetime * 0.25f) / travelTime, 0f, 1f);

            Vector2 head = Vector2.Lerp(tracer.Start, tracer.End, headT);
            Vector2 tail = Vector2.Lerp(tracer.Start, tracer.End, tailT);
            Vector2 segment = head - tail;
            float length = segment.Length();
            if (length < 1f)
                continue;

            Vector2 center = (head + tail) * 0.5f;
            float segmentAngle = MathF.Atan2(segment.Y, segment.X);

            DrawSegment(spriteBatch, circleTexture, center, segmentAngle, origin,
                length, tracer.Width * 3f, config.TintColor * (0.2f * fade));
            DrawSegment(spriteBatch, circleTexture, center, segmentAngle, origin,
                length, tracer.Width * (1f + jitter * 0.15f), config.TintColor * (0.85f * fade));
            DrawSegment(spriteBatch, circleTexture, center, segmentAngle, origin,
                length, Math.Max(1.5f, tracer.Width * 0.45f), Color.White * (0.9f * fade));
        }
    }

    private static void DrawSegment(SpriteBatch spriteBatch, Texture2D circleTexture,
        Vector2 center, float angle, Vector2 origin, float length, float thickness, Color color)
    {
        spriteBatch.Draw(circleTexture, center, null, color, angle,
            origin, new Vector2(length / circleTexture.Width, thickness / circleTexture.Height),
            SpriteEffects.None, 0f);
    }

    private static Vector2 Rotate(Vector2 vector, float radians)
    {
        float cos = MathF.Cos(radians);
        float sin = MathF.Sin(radians);

        return new Vector2(
            vector.X * cos - vector.Y * sin,
            vector.X * sin + vector.Y * cos);
    }
}

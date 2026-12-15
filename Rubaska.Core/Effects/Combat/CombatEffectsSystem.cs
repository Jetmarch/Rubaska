using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Rubaska.Core.Config;
using Rubaska.Core.Rendering;

namespace Rubaska.Core.Effects;

/// <summary>
/// Owns pooled gameplay combat particles, impact/death flashes and chain
/// lightning arcs for the arena. Subscribes to visual combat notifications on
/// the <see cref="EventBus"/>; all timing runs through <see cref="GameTime"/>.
/// </summary>
class CombatEffectsSystem
{
    private const int MaxParticles = 1024;
    private const int MaxFlashes = 128;
    private const int MaxBolts = 128;
    private const float BoltLifetime = 0.14f;

    private struct CombatParticle
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Height;
        public float VerticalVelocity;
        public float Age;
        public float Lifetime;
        public float StartScale;
        public float EndScale;
        public Color Color;
        public float DragPerSecond;
    }

    private struct CombatFlash
    {
        public Vector2 Position;
        public float Age;
        public float Lifetime;
        public float StartScale;
        public float EndScale;
        public Color Color;
    }

    private struct CombatBolt
    {
        public Vector2 Start;
        public Vector2 End;
        public float Age;
        public float Lifetime;
        public float Width;
        public Color Color;
        public float Seed;
    }

    private readonly CombatParticle[] particles = new CombatParticle[MaxParticles];
    private readonly CombatFlash[] flashes = new CombatFlash[MaxFlashes];
    private readonly CombatBolt[] bolts = new CombatBolt[MaxBolts];
    private readonly Random random = new Random();

    private int particleCount;
    private int flashCount;
    private int boltCount;
    private int particleOverwrite;
    private int flashOverwrite;
    private int boltOverwrite;

    private Texture2D circleTexture;
    private Texture2D ringTexture;
    private Texture2D blankTexture;

    public void LoadContent(GraphicsDevice graphicsDevice, ContentManager content)
    {
        circleTexture = TextureFactory.CreateCircle(graphicsDevice, 32, false);
        ringTexture = TextureFactory.CreateCircle(graphicsDevice, 64, true);
        blankTexture = content.Load<Texture2D>("Sprites/blank");

        Clear();

        EventBus.Subscribe<EnemyDamaged>(OnEnemyDamaged);
        EventBus.Subscribe<EnemyKilled>(OnEnemyKilled);
        EventBus.Subscribe<LightningChainArc>(OnLightningChainArc);
    }

    public void Unload()
    {
        EventBus.Unsubscribe<EnemyDamaged>(OnEnemyDamaged);
        EventBus.Unsubscribe<EnemyKilled>(OnEnemyKilled);
        EventBus.Unsubscribe<LightningChainArc>(OnLightningChainArc);

        Clear();
    }

    public void Clear()
    {
        particleCount = 0;
        flashCount = 0;
        boltCount = 0;
    }

    private void OnEnemyDamaged(EnemyDamaged evt)
    {
        if (!evt.PlayHitEffect)
            return;

        IHitEffect effect = CombatEffectRegistry<IHitEffect>.Resolve(evt.HitEffectKey);
        effect?.Play(this, new CombatHitContext(evt.Position, evt.Direction, GameConfig.GetHitEffect(evt.HitEffectKey)));
    }

    private void OnEnemyKilled(EnemyKilled evt)
    {
        IDeathEffect effect = CombatEffectRegistry<IDeathEffect>.Resolve(evt.DeathEffectKey);
        effect?.Play(this, new CombatDeathContext(evt.Position, evt.Direction, GameConfig.GetDeathEffect(evt.DeathEffectKey)));
    }

    private void OnLightningChainArc(LightningChainArc evt)
    {
        Color arcColor = new Color(0.6f, 0.92f, 1f);
        SpawnBolt(evt.Start, evt.End, BoltLifetime, 3f, arcColor);
        SpawnFlash(evt.End, 6f, 18f, 0.12f, arcColor * 0.8f);
    }

    public void EmitCone(Vector2 position, Vector2 direction, float spreadDegrees,
        int count, float speedMin, float speedMax, float lifetimeMin, float lifetimeMax,
        float scaleMin, float scaleMax, Color color, float dragPerSecond)
    {
        bool radial = direction.LengthSquared() < 0.0001f || spreadDegrees >= 360f;
        float baseAngle = radial ? 0f : MathF.Atan2(direction.Y, direction.X);
        float halfSpread = MathHelper.ToRadians(MathF.Max(0f, spreadDegrees) * 0.5f);

        for (int i = 0; i < count; i++)
        {
            float angle = radial
                ? (float)random.NextDouble() * MathHelper.TwoPi
                : baseAngle + ((float)random.NextDouble() * 2f - 1f) * halfSpread;

            float speed = MathHelper.Lerp(speedMin, speedMax, (float)random.NextDouble());
            float scale = MathHelper.Lerp(scaleMin, scaleMax, (float)random.NextDouble());

            SpawnParticle(
                position,
                new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed,
                MathHelper.Lerp(lifetimeMin, lifetimeMax, (float)random.NextDouble()),
                scale,
                scale * 0.35f,
                color,
                dragPerSecond);
        }
    }

    public void SpawnParticle(Vector2 position, Vector2 velocity, float lifetime,
        float startScale, float endScale, Color color, float dragPerSecond)
    {
        int index = particleCount < MaxParticles ? particleCount++ : NextIndex(ref particleOverwrite, MaxParticles);

        particles[index] = new CombatParticle
        {
            Position = position,
            Velocity = velocity,
            Height = 14f + (float)random.NextDouble() * 10f,
            VerticalVelocity = 20f + (float)random.NextDouble() * 40f,
            Age = 0f,
            Lifetime = Math.Max(0.01f, lifetime),
            StartScale = startScale,
            EndScale = endScale,
            Color = color,
            DragPerSecond = dragPerSecond,
        };
    }

    public void SpawnFlash(Vector2 position, float startScale, float endScale, float duration, Color color)
    {
        int index = flashCount < MaxFlashes ? flashCount++ : NextIndex(ref flashOverwrite, MaxFlashes);

        flashes[index] = new CombatFlash
        {
            Position = position,
            Age = 0f,
            Lifetime = Math.Max(0.01f, duration),
            StartScale = startScale,
            EndScale = endScale,
            Color = color,
        };
    }

    public void SpawnBolt(Vector2 start, Vector2 end, float duration, float width, Color color)
    {
        int index = boltCount < MaxBolts ? boltCount++ : NextIndex(ref boltOverwrite, MaxBolts);

        bolts[index] = new CombatBolt
        {
            Start = start,
            End = end,
            Age = 0f,
            Lifetime = Math.Max(0.01f, duration),
            Width = width,
            Color = color,
            Seed = (float)random.NextDouble() * 100f,
        };
    }

    private static int NextIndex(ref int overwrite, int capacity)
    {
        int index = overwrite;
        overwrite = (overwrite + 1) % capacity;
        return index;
    }

    public void Update(GameTime gameTime)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (elapsed <= 0f)
            return;

        for (int i = particleCount - 1; i >= 0; i--)
        {
            CombatParticle particle = particles[i];
            particle.Age += elapsed;
            if (particle.Age >= particle.Lifetime)
            {
                RemoveAt(particles, ref particleCount, i);
                continue;
            }

            particle.Velocity *= MathF.Max(0f, 1f - particle.DragPerSecond * elapsed);
            particle.Position += particle.Velocity * elapsed;
            particle.VerticalVelocity -= 160f * elapsed;
            particle.Height = MathF.Max(2f, particle.Height + particle.VerticalVelocity * elapsed);
            particles[i] = particle;
        }

        for (int i = flashCount - 1; i >= 0; i--)
        {
            CombatFlash flash = flashes[i];
            flash.Age += elapsed;
            if (flash.Age >= flash.Lifetime)
                RemoveAt(flashes, ref flashCount, i);
            else
                flashes[i] = flash;
        }

        for (int i = boltCount - 1; i >= 0; i--)
        {
            CombatBolt bolt = bolts[i];
            bolt.Age += elapsed;
            if (bolt.Age >= bolt.Lifetime)
                RemoveAt(bolts, ref boltCount, i);
            else
                bolts[i] = bolt;
        }
    }

    private static void RemoveAt<T>(T[] items, ref int count, int index)
    {
        count--;
        items[index] = items[count];
    }

    public void Draw(BillboardRenderer renderer, ArenaCamera camera, ArenaLighting lighting)
    {
        Vector2 origin = new Vector2(0.5f);
        const float flashHeight = 16f;

        for (int i = 0; i < flashCount; i++)
        {
            CombatFlash flash = flashes[i];
            float t = MathHelper.Clamp(flash.Age / flash.Lifetime, 0f, 1f);
            float fade = 1f - t;

            float coreSize = MathHelper.Lerp(flash.StartScale, flash.StartScale * 0.2f, t);
            renderer.DrawSprite(camera, circleTexture, null, flash.Position, flashHeight,
                coreSize, coreSize, origin, 0f, flash.Color * (0.6f * fade), additive: true);

            float ringSize = MathHelper.Lerp(flash.StartScale, flash.EndScale, t);
            renderer.DrawSprite(camera, ringTexture, null, flash.Position, flashHeight,
                ringSize, ringSize, origin, 0f, flash.Color * fade, additive: true);

            lighting.SubmitPointLight(flash.Position, flashHeight, flash.Color, ringSize * 5f, fade * 1.2f);
        }

        for (int i = 0; i < boltCount; i++)
            DrawBolt(renderer, camera, lighting, bolts[i]);

        for (int i = 0; i < particleCount; i++)
        {
            CombatParticle particle = particles[i];
            float t = MathHelper.Clamp(particle.Age / particle.Lifetime, 0f, 1f);
            float scale = MathHelper.Lerp(particle.StartScale, particle.EndScale, t);

            renderer.DrawSprite(camera, circleTexture, null, particle.Position, particle.Height,
                scale, scale, origin, 0f, particle.Color * (1f - t), additive: true);
        }
    }

    private void DrawBolt(BillboardRenderer renderer, ArenaCamera camera, ArenaLighting lighting, CombatBolt bolt)
    {
        const int segments = 5;
        const float boltHeight = 18f;
        Vector2 delta = bolt.End - bolt.Start;
        float length = delta.Length();
        if (length < 1f)
            return;

        Vector2 perpendicular = new Vector2(-delta.Y, delta.X) / length;
        float fade = 1f - MathHelper.Clamp(bolt.Age / bolt.Lifetime, 0f, 1f);
        Color color = bolt.Color * fade;

        Span<Vector3> points = stackalloc Vector3[segments + 1];
        points[0] = new Vector3(bolt.Start.X, boltHeight, bolt.Start.Y);
        points[segments] = new Vector3(bolt.End.X, boltHeight, bolt.End.Y);

        for (int i = 1; i < segments; i++)
        {
            float t = i / (float)segments;
            float jitter = MathF.Sin(bolt.Seed + bolt.Age * 60f + i * 2.7f) * length * 0.09f;
            Vector2 flat = Vector2.Lerp(bolt.Start, bolt.End, t) + perpendicular * jitter;
            float verticalJitter = MathF.Cos(bolt.Seed * 1.7f + bolt.Age * 50f + i * 3.1f) * length * 0.05f;
            points[i] = new Vector3(flat.X, boltHeight + verticalJitter, flat.Y);
        }

        for (int i = 0; i < segments; i++)
            renderer.DrawBeam3D(camera, blankTexture, points[i], points[i + 1], bolt.Width * 2.5f, color * 0.25f);

        for (int i = 0; i < segments; i++)
            renderer.DrawBeam3D(camera, blankTexture, points[i], points[i + 1], bolt.Width, color);

        lighting.SubmitPointLight((bolt.Start + bolt.End) * 0.5f, boltHeight, bolt.Color, length * 0.6f + 40f, fade);
    }
}

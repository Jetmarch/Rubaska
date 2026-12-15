using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Effects;

readonly struct CombatHitContext
{
    public Vector2 Position { get; }
    public Vector2 Direction { get; }
    public HitEffectConfig Config { get; }

    public CombatHitContext(Vector2 position, Vector2 direction, HitEffectConfig config)
    {
        Position = position;
        Direction = direction;
        Config = config;
    }
}

readonly struct CombatDeathContext
{
    public Vector2 Position { get; }
    public Vector2 Direction { get; }
    public DeathEffectConfig Config { get; }

    public CombatDeathContext(Vector2 position, Vector2 direction, DeathEffectConfig config)
    {
        Position = position;
        Direction = direction;
        Config = config;
    }
}

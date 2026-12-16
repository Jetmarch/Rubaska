using System;
using Microsoft.Xna.Framework;
using Rubaska.Core.Config;

namespace Rubaska.Core.Audio;

/// <summary>
/// Translates gameplay notifications from the <see cref="EventBus"/> into audio cues.
/// Keeps sound playback decoupled from combat entities and visual effects.
/// </summary>
sealed class GameAudioSystem
{
    private readonly IAudioService audio;
    private readonly Random random = new Random();

    public GameAudioSystem(IAudioService audio)
    {
        this.audio = audio;
    }

    public void LoadContent()
    {
        EventBus.Subscribe<EnemyDamaged>(OnEnemyDamaged);
        EventBus.Subscribe<EnemyKilled>(OnEnemyKilled);
        EventBus.Subscribe<LightningChainArc>(OnLightningChainArc);
        EventBus.Subscribe<PlayerDamaged>(OnPlayerDamaged);
        EventBus.Subscribe<PlayerDied>(OnPlayerDied);
        EventBus.Subscribe<PlayerLeveledUp>(OnPlayerLeveledUp);
    }

    public void Unload()
    {
        EventBus.Unsubscribe<EnemyDamaged>(OnEnemyDamaged);
        EventBus.Unsubscribe<EnemyKilled>(OnEnemyKilled);
        EventBus.Unsubscribe<LightningChainArc>(OnLightningChainArc);
        EventBus.Unsubscribe<PlayerDamaged>(OnPlayerDamaged);
        EventBus.Unsubscribe<PlayerDied>(OnPlayerDied);
        EventBus.Unsubscribe<PlayerLeveledUp>(OnPlayerLeveledUp);
    }

    private float RandomPitch(float amount = 0.08f) => ((float)random.NextDouble() * 2f - 1f) * amount;

    private void OnEnemyDamaged(EnemyDamaged evt)
    {
        if (!evt.PlayHitEffect)
            return;

        if (GameConfig.Audio.HitSounds.TryGetValue(evt.HitEffectKey, out string cue))
            audio.PlayCue(cue, pitch: RandomPitch());
    }

    private void OnEnemyKilled(EnemyKilled evt)
    {
        audio.PlayCue("monsterKilled", gain: 0.8f, pitch: RandomPitch(0.06f));

        if (!string.IsNullOrEmpty(evt.DeathEffectKey)
            && GameConfig.Audio.DeathSounds.TryGetValue(evt.DeathEffectKey, out string cue)
            && cue != "monsterKilled")
        {
            audio.PlayCue(cue, pitch: RandomPitch(0.05f));
        }
    }

    private void OnLightningChainArc(LightningChainArc evt)
    {
        audio.PlayCue("lightningZap", pitch: RandomPitch(0.12f));
    }

    private void OnPlayerDamaged(PlayerDamaged evt)
    {
        audio.PlayCue("playerHurt", pitch: RandomPitch(0.05f));
    }

    private void OnPlayerDied(PlayerDied evt)
    {
        audio.StopAllSynth();
        audio.PlayCue("playerKilled");
    }

    private void OnPlayerLeveledUp(PlayerLeveledUp evt)
    {
        audio.PlayCue("levelUp");
    }
}

namespace Rubaska.Core.Audio;

static class AudioServiceExtensions
{
    /// <summary>
    /// Plays a sound cue through the first available backend: real-time libpd rack slot,
    /// pre-baked libpd SoundEffect, legacy fallback SoundEffect, or silence.
    /// </summary>
    public static void PlayCue(this IAudioService audio, string key, float gain = 1f, float pitch = 0f, float pan = 0f)
    {
        if (audio == null || string.IsNullOrEmpty(key))
            return;

        float pitchMultiplier = 1f + pitch * 0.5f;
        ISynthVoice voice = audio.PlaySynth(key, gain, pan, v => v.SetParam("pitch", pitchMultiplier));
        if (voice == null)
            audio.PlayBaked(key, gain, pitch, pan);
    }
}

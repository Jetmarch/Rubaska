using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Rubaska.Core.Settings;

namespace Rubaska.Core.Audio;

/// <summary>
/// Handle to a live libpd voice (one-shot or continuous loop). Parameter
/// changes are forwarded to the voice's Pure Data patch receivers.
/// </summary>
interface ISynthVoice
{
    bool IsActive { get; }
    void SetParam(string name, float value);
    void SendBang(string name);
    void SetGain(float gain);
    void SetPan(float pan);
    void Stop(float releaseSeconds = 0.05f);
}

/// <summary>
/// Game-wide audio facade. Plays pre-baked libpd <see cref="Microsoft.Xna.Framework.Audio.SoundEffect"/>s
/// for short static cues and streams real-time libpd synthesis through OpenAL for
/// parameterized and continuous sounds.
/// </summary>
interface IAudioService : IDisposable
{
    bool IsAvailable { get; }
    void Initialize(ContentManager content);
    void Update(GameTime gameTime);
    void ApplySettings(RubaskaSettings settings);
    void Reload();

    void PlayBaked(string key, float volume = 1f, float pitch = 0f, float pan = 0f);
    ISynthVoice PlaySynth(string key, float gain = 1f, float pan = 0f, Action<ISynthVoice> configure = null);
    void StopAllSynth();
}

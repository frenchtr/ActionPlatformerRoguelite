using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    /// <summary>
    /// Player listening levels for the four buses exposed in the pause settings page.
    /// UI and Stinger stay at the mixer's full trim.
    /// </summary>
    public sealed class PlayerAudioSettings
    {
        public const float DefaultLevel = 1f;

        public PlayerAudioSettings(float master, float music, float ambience, float sfx)
        {
            this.Master = Clamp(master);
            this.Music = Clamp(music);
            this.Ambience = Clamp(ambience);
            this.Sfx = Clamp(sfx);
        }

        public static PlayerAudioSettings Full { get; } = new PlayerAudioSettings(
            DefaultLevel,
            DefaultLevel,
            DefaultLevel,
            DefaultLevel);

        public float Master { get; }

        public float Music { get; }

        public float Ambience { get; }

        public float Sfx { get; }

        public float Get(AudioBus bus)
        {
            return bus switch
            {
                AudioBus.Master => this.Master,
                AudioBus.Music => this.Music,
                AudioBus.Ambience => this.Ambience,
                AudioBus.Sfx => this.Sfx,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(bus),
                    bus,
                    "Only Master, Music, Ambience, and SFX are player volumes."),
            };
        }

        public PlayerAudioSettings With(AudioBus bus, float linear01)
        {
            var value = Clamp(linear01);
            return bus switch
            {
                AudioBus.Master => new PlayerAudioSettings(value, this.Music, this.Ambience, this.Sfx),
                AudioBus.Music => new PlayerAudioSettings(this.Master, value, this.Ambience, this.Sfx),
                AudioBus.Ambience => new PlayerAudioSettings(this.Master, this.Music, value, this.Sfx),
                AudioBus.Sfx => new PlayerAudioSettings(this.Master, this.Music, this.Ambience, value),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(bus),
                    bus,
                    "Only Master, Music, Ambience, and SFX are player volumes."),
            };
        }

        public void Apply(IAudioService audio)
        {
            if (audio == null)
            {
                return;
            }

            audio.SetBusVolume(AudioBus.Master, this.Master);
            audio.SetBusVolume(AudioBus.Music, this.Music);
            audio.SetBusVolume(AudioBus.Ambience, this.Ambience);
            audio.SetBusVolume(AudioBus.Sfx, this.Sfx);
        }

        public static float Clamp(float linear01)
        {
            if (float.IsNaN(linear01) || float.IsInfinity(linear01))
            {
                return DefaultLevel;
            }

            return Mathf.Clamp01(linear01);
        }
    }
}

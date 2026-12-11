using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    /// <summary>
    /// Humble ScriptableObject host for <see cref="AudioService"/>. Holds the mixer and
    /// snapshot references and forwards interface calls; contains no playback logic of its own.
    /// </summary>
    [CreateAssetMenu(menuName = "Scriptables/Services/Audio Service")]
    public sealed class ScriptableAudioService : ScriptableObject, IAudioService
    {
        [SerializeField]
        private AudioMixer mixer;

        [SerializeField]
        private AudioMixerSnapshot gameplaySnapshot;

        [SerializeField]
        private AudioMixerSnapshot pausedSnapshot;

        [SerializeField]
        private AudioMixerSnapshot bossSnapshot;

        [SerializeField]
        private AudioMixerSnapshot runEndSnapshot;

        private AudioService service;

        private IPlayerAudioSettingsStore settingsStore;

        internal IPlayerAudioSettingsStore SettingsStore
        {
            get => this.settingsStore ??= new PlayerAudioSettingsPrefsStore();
            set => this.settingsStore = value;
        }

        public void Initialize()
        {
            this.service ??= new AudioService(this.mixer, this.BuildSnapshotMap());
            this.service.Initialize();
            // AudioService.Initialize forces every exposed trim to 0 dB. Reapply the
            // player's saved levels after that reset so a relaunch keeps their mix.
            this.SettingsStore.Load().Apply(this);
        }

        public void Dispose()
        {
            this.service?.Dispose();
            this.service = null;
        }

        public void Play(SoundCue cue)
        {
            this.Play(cue, 1f);
        }

        public void Play(SoundCue cue, float volume)
        {
            this.EnsureInitialized();
            this.service?.Play(cue, volume);
        }

        public void PlayAt(SoundCue cue, Vector3 worldPosition)
        {
            this.EnsureInitialized();
            this.service?.PlayAt(cue, worldPosition);
        }

        public void Stop(SoundCue cue)
        {
            this.EnsureInitialized();
            this.service?.Stop(cue);
        }

        public void Crossfade(SoundCue cue, float durationSeconds)
        {
            this.EnsureInitialized();
            this.service?.Crossfade(cue, durationSeconds);
        }

        public void TransitionTo(AudioSnapshotId snapshot)
        {
            this.EnsureInitialized();
            this.service?.TransitionTo(snapshot);
        }

        public void SetBusVolume(AudioBus bus, float linear01)
        {
            this.EnsureInitialized();
            this.service?.SetBusVolume(bus, linear01);
        }

        private void EnsureInitialized()
        {
            if (this.service != null && this.service.IsInitialized)
            {
                return;
            }

            this.Initialize();
        }

        private Dictionary<AudioSnapshotId, AudioMixerSnapshot> BuildSnapshotMap()
        {
            return new Dictionary<AudioSnapshotId, AudioMixerSnapshot>
            {
                [AudioSnapshotId.Gameplay] = this.gameplaySnapshot,
                [AudioSnapshotId.Paused] = this.pausedSnapshot,
                [AudioSnapshotId.Boss] = this.bossSnapshot,
                [AudioSnapshotId.RunEnd] = this.runEndSnapshot,
            };
        }
    }
}

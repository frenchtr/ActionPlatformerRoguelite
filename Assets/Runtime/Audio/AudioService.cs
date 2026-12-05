using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    /// <summary>
    /// Plain playback host. Owns the voice pool, mixer group routing, and snapshot transitions.
    /// Calls before <see cref="Initialize"/> are no-ops.
    /// </summary>
    public sealed class AudioService : IAudioService, IDisposable
    {
        private const int MusicVoiceCount = 1;
        private const int AmbienceVoiceCount = 1;
        private const int StingerVoiceCount = 2;
        private const int SfxVoiceCount = 16;
        private const int UiVoiceCount = 4;
        private const float FullVolumeDb = 0f;
        private const float SilentVolumeDb = -80f;

        private readonly AudioMixer mixer;
        private readonly IReadOnlyDictionary<AudioSnapshotId, AudioMixerSnapshot> snapshotAssets;
        private readonly Dictionary<AudioBus, List<Voice>> voicesByBus = new();
        private readonly Dictionary<SoundCue, float> lastPlayTime = new();

        private GameObject root;
        private bool isInitialized;
        private AudioSnapshotId currentSnapshot = AudioSnapshotId.Gameplay;

        public AudioService(
            AudioMixer mixer,
            IReadOnlyDictionary<AudioSnapshotId, AudioMixerSnapshot> snapshots = null)
        {
            this.mixer = mixer;
            this.snapshotAssets = snapshots ?? new Dictionary<AudioSnapshotId, AudioMixerSnapshot>();
        }

        public bool IsInitialized => this.isInitialized;

        public AudioSnapshotId CurrentSnapshot => this.currentSnapshot;

        public void Initialize()
        {
            if (this.isInitialized)
            {
                return;
            }

            this.root = new GameObject("AudioRoot");
            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.Object.DontDestroyOnLoad(this.root);
            }

            this.BuildPool(AudioBus.Music, MusicVoiceCount);
            this.BuildPool(AudioBus.Ambience, AmbienceVoiceCount);
            this.BuildPool(AudioBus.Stinger, StingerVoiceCount);
            this.BuildPool(AudioBus.Sfx, SfxVoiceCount);
            this.BuildPool(AudioBus.Ui, UiVoiceCount);
            this.ResetExposedVolumes();
            this.isInitialized = true;
        }

        public void Dispose()
        {
            if (!this.isInitialized)
            {
                return;
            }

            if (this.root != null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(this.root);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(this.root);
                }

                this.root = null;
            }

            this.voicesByBus.Clear();
            this.lastPlayTime.Clear();
            this.currentSnapshot = AudioSnapshotId.Gameplay;
            this.isInitialized = false;
        }

        public void Play(SoundCue cue)
        {
            if (!this.isInitialized || cue == null)
            {
                return;
            }

            var resource = cue.ResolvePlayResource();
            if (resource == null)
            {
                return;
            }

            if (cue.Bus == AudioBus.Master)
            {
                return;
            }

            if (cue.MinInterval > 0f
                && this.lastPlayTime.TryGetValue(cue, out var last)
                && Time.unscaledTime - last < cue.MinInterval)
            {
                return;
            }

            if (!this.voicesByBus.TryGetValue(cue.Bus, out var voices) || voices.Count == 0)
            {
                return;
            }

            var voice = this.SelectVoice(voices, cue);
            if (voice == null)
            {
                return;
            }

            AssignResource(voice.Source, resource);
            voice.Source.spatialBlend = 0f;
            voice.Source.volume = 1f;
            voice.Source.mute = false;
            voice.Source.ignoreListenerPause = cue.Bus == AudioBus.Ui || cue.Bus == AudioBus.Stinger;
            var looping = cue.Bus == AudioBus.Music || cue.Bus == AudioBus.Ambience;
            voice.Source.loop = looping;
            voice.Source.Play();
            voice.Cue = cue;
            voice.StartedAt = Time.unscaledTime;
            voice.IsLooping = looping || voice.Source.loop;
            this.lastPlayTime[cue] = voice.StartedAt;
        }

        private static void AssignResource(AudioSource source, AudioResource resource)
        {
            if (resource is AudioClip clip)
            {
                // Prefer the classic clip path for AudioClip resources; ARC assets use resource.
                source.clip = clip;
                return;
            }

            source.clip = null;
            source.resource = resource;
        }

        public void Stop(SoundCue cue)
        {
            if (!this.isInitialized || cue == null)
            {
                return;
            }

            if (!this.voicesByBus.TryGetValue(cue.Bus, out var voices))
            {
                return;
            }

            for (var i = 0; i < voices.Count; i++)
            {
                var voice = voices[i];
                if (!ReferenceEquals(voice.Cue, cue))
                {
                    continue;
                }

                voice.Source.Stop();
                voice.Source.loop = false;
                voice.Cue = null;
                voice.IsLooping = false;
            }
        }

        public void TransitionTo(AudioSnapshotId snapshot)
        {
            if (!this.isInitialized || this.mixer == null)
            {
                return;
            }

            if (!this.snapshotAssets.TryGetValue(snapshot, out var target) || target == null)
            {
                return;
            }

            var seconds = DefaultAudioMixerContract.GetTransitionSeconds(this.currentSnapshot, snapshot);
            this.mixer.TransitionToSnapshots(new[] { target }, new[] { 1f }, seconds);
            this.currentSnapshot = snapshot;
        }

        public void SetBusVolume(AudioBus bus, float linear01)
        {
            if (!this.isInitialized || this.mixer == null)
            {
                return;
            }

            var parameter = DefaultAudioMixerContract.GetVolumeParameterName(bus);
            this.mixer.SetFloat(parameter, LinearToDecibels(linear01));
        }

        /// <summary>
        /// Test seam: count voices currently claimed by <paramref name="cue"/>.
        /// </summary>
        internal int CountActiveVoices(SoundCue cue)
        {
            if (!this.isInitialized || cue == null || !this.voicesByBus.TryGetValue(cue.Bus, out var voices))
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < voices.Count; i++)
            {
                var voice = voices[i];
                if (IsVoiceBusy(voice) && ReferenceEquals(voice.Cue, cue))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Test seam: total pooled voices for a bus.
        /// </summary>
        internal int GetPoolSize(AudioBus bus)
        {
            return this.voicesByBus.TryGetValue(bus, out var voices) ? voices.Count : 0;
        }

        private void BuildPool(AudioBus bus, int count)
        {
            var group = this.FindGroup(DefaultAudioMixerContract.GetOutputGroupName(bus));
            var voices = new List<Voice>(count);
            for (var i = 0; i < count; i++)
            {
                var go = new GameObject($"{bus}_{i}");
                go.transform.SetParent(this.root.transform, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.outputAudioMixerGroup = group;
                voices.Add(new Voice(source));
            }

            this.voicesByBus[bus] = voices;
        }

        private AudioMixerGroup FindGroup(string name)
        {
            if (this.mixer == null)
            {
                return null;
            }

            var matches = this.mixer.FindMatchingGroups(name);
            if (matches == null || matches.Length == 0)
            {
                return null;
            }

            for (var i = 0; i < matches.Length; i++)
            {
                if (matches[i] != null && matches[i].name == name)
                {
                    return matches[i];
                }
            }

            return matches[0];
        }

        private void ResetExposedVolumes()
        {
            if (this.mixer == null)
            {
                return;
            }

            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                var parameter = DefaultAudioMixerContract.GetVolumeParameterName(bus);
                this.mixer.SetFloat(parameter, FullVolumeDb);
            }
        }

        private Voice SelectVoice(List<Voice> voices, SoundCue cue)
        {
            Voice free = null;
            Voice oldestSameCue = null;
            Voice oldestStealable = null;
            var activeForCue = 0;

            for (var i = 0; i < voices.Count; i++)
            {
                var voice = voices[i];
                if (!IsVoiceBusy(voice))
                {
                    voice.Cue = null;
                    voice.IsLooping = false;
                    free ??= voice;
                    continue;
                }

                if (ReferenceEquals(voice.Cue, cue))
                {
                    activeForCue++;
                    if (oldestSameCue == null || voice.StartedAt < oldestSameCue.StartedAt)
                    {
                        oldestSameCue = voice;
                    }
                }

                if (!voice.IsLooping
                    && (oldestStealable == null || voice.StartedAt < oldestStealable.StartedAt))
                {
                    oldestStealable = voice;
                }
            }

            if (activeForCue >= cue.VoiceCap)
            {
                return oldestSameCue;
            }

            if (free != null)
            {
                return free;
            }

            return oldestStealable;
        }

        private static bool IsVoiceBusy(Voice voice)
        {
            if (voice.Cue == null)
            {
                return false;
            }

            if (voice.IsLooping)
            {
                return true;
            }

            // Edit Mode has no audio device; keep claimed one-shots busy until stolen or stopped.
            if (!UnityEngine.Application.isPlaying)
            {
                return true;
            }

            return voice.Source.isPlaying;
        }

        private static float LinearToDecibels(float linear01)
        {
            linear01 = Mathf.Clamp01(linear01);
            if (linear01 <= 0.0001f)
            {
                return SilentVolumeDb;
            }

            return Mathf.Log10(linear01) * 20f;
        }

        private sealed class Voice
        {
            public Voice(AudioSource source)
            {
                this.Source = source;
            }

            public AudioSource Source { get; }

            public SoundCue Cue { get; set; }

            public float StartedAt { get; set; }

            public bool IsLooping { get; set; }
        }
    }
}

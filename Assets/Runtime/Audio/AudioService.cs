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
        private const int MusicVoiceCount = 2;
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
        private AudioFadeDriver fadeDriver;
        private MusicFade musicFade;
        private bool isInitialized;
        private AudioSnapshotId currentSnapshot = AudioSnapshotId.Gameplay;
        private bool snapshotBlendActive;
        private AudioMixerSnapshot snapshotBlendFrom;
        private AudioMixerSnapshot snapshotBlendTo;
        private SnapshotBlend snapshotBlend;

        public AudioService(
            AudioMixer mixer,
            IReadOnlyDictionary<AudioSnapshotId, AudioMixerSnapshot> snapshots = null)
        {
            this.mixer = mixer;
            this.snapshotAssets = snapshots ?? new Dictionary<AudioSnapshotId, AudioMixerSnapshot>();
        }

        public bool IsInitialized => this.isInitialized;

        public AudioSnapshotId CurrentSnapshot => this.currentSnapshot;

        internal bool SnapshotBlendActive => this.snapshotBlendActive;

        internal float SnapshotBlendWeight => this.snapshotBlend.Weight;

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

            this.fadeDriver = this.root.AddComponent<AudioFadeDriver>();
            this.fadeDriver.Bind(this);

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

            this.musicFade = default;
            this.ClearSnapshotBlend();
            if (this.fadeDriver != null)
            {
                this.fadeDriver.Bind(null);
                this.fadeDriver = null;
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

            if (cue.ResolvePlayResource() == null)
            {
                return;
            }

            if (cue.Bus == AudioBus.Master)
            {
                return;
            }

            if (cue.Bus == AudioBus.Music)
            {
                this.FinishMusicFade();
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

            this.StartVoice(voice, cue, volume: 1f);
        }

        public void Stop(SoundCue cue)
        {
            if (!this.isInitialized || cue == null)
            {
                return;
            }

            if (cue.Bus == AudioBus.Music
                && this.musicFade.Active
                && (ReferenceEquals(this.musicFade.IncomingCue, cue)
                    || (this.musicFade.Outgoing != null && ReferenceEquals(this.musicFade.Outgoing.Cue, cue))))
            {
                this.FinishMusicFade();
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

                this.ReleaseVoice(voice);
            }
        }

        /// <inheritdoc />
        public void Crossfade(SoundCue cue, float durationSeconds)
        {
            if (!this.isInitialized)
            {
                return;
            }

            if (cue != null && cue.Bus != AudioBus.Music)
            {
                return;
            }

            if (cue != null && cue.ResolvePlayResource() == null)
            {
                cue = null;
            }

            if (durationSeconds <= 0f)
            {
                this.HardCutMusic(cue);
                return;
            }

            if (!this.voicesByBus.TryGetValue(AudioBus.Music, out var voices) || voices.Count == 0)
            {
                return;
            }

            var outgoing = this.FindBusyMusicVoice(voices);
            if (outgoing != null && cue != null && ReferenceEquals(outgoing.Cue, cue) && !this.musicFade.Active)
            {
                outgoing.Source.volume = 1f;
                return;
            }

            this.FinishMusicFade();

            Voice incoming = null;
            if (cue != null)
            {
                incoming = this.FindFreeMusicVoice(voices, exclude: outgoing);
                if (incoming == null)
                {
                    this.HardCutMusic(cue);
                    return;
                }

                this.StartVoice(incoming, cue, volume: 0f);
            }

            if (outgoing == null)
            {
                if (incoming != null)
                {
                    incoming.Source.volume = 1f;
                }

                return;
            }

            this.musicFade = new MusicFade
            {
                Active = true,
                Outgoing = outgoing,
                Incoming = incoming,
                IncomingCue = cue,
                Duration = Mathf.Max(0.01f, durationSeconds),
                Elapsed = 0f,
                OutStartVolume = outgoing.Source.volume,
                InStartVolume = incoming != null ? incoming.Source.volume : 0f,
            };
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

            if (snapshot == this.currentSnapshot && !this.snapshotBlendActive)
            {
                return;
            }

            var fromId = this.currentSnapshot;
            this.snapshotAssets.TryGetValue(fromId, out var from);
            var seconds = DefaultAudioMixerContract.GetTransitionSeconds(fromId, snapshot);
            this.currentSnapshot = snapshot;

            if (from == null || ReferenceEquals(from, target) || seconds <= 0f)
            {
                this.ClearSnapshotBlend();
                this.mixer.TransitionToSnapshots(new[] { target }, new[] { 1f }, 0f);
                return;
            }

            // Apply weights ourselves. The mixer's own transition clock stops when pause
            // sets timeScale to 0, so a 0.2s Paused blend would never arrive.
            this.snapshotBlendActive = true;
            this.snapshotBlendFrom = from;
            this.snapshotBlendTo = target;
            this.snapshotBlend = new SnapshotBlend { Duration = seconds };
            this.ApplySnapshotBlend();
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

        /// <summary>
        /// Test seam: source volume for the first busy voice of <paramref name="cue"/>.
        /// </summary>
        internal float GetVoiceVolume(SoundCue cue)
        {
            if (!this.isInitialized || cue == null || !this.voicesByBus.TryGetValue(cue.Bus, out var voices))
            {
                return 0f;
            }

            for (var i = 0; i < voices.Count; i++)
            {
                var voice = voices[i];
                if (IsVoiceBusy(voice) && ReferenceEquals(voice.Cue, cue))
                {
                    return voice.Source.volume;
                }
            }

            return 0f;
        }

        /// <summary>
        /// Advances Music crossfades and snapshot blends. Called by <see cref="AudioFadeDriver"/>
        /// with unscaled delta time, and by Edit Mode tests.
        /// </summary>
        internal void TickFades(float deltaTime)
        {
            if (!this.isInitialized)
            {
                return;
            }

            var delta = Mathf.Max(0f, deltaTime);
            this.TickSnapshotBlend(delta);

            if (!this.musicFade.Active)
            {
                return;
            }

            this.musicFade.Elapsed += delta;
            var t = Mathf.Clamp01(this.musicFade.Elapsed / this.musicFade.Duration);

            if (this.musicFade.Outgoing != null)
            {
                this.musicFade.Outgoing.Source.volume = Mathf.Lerp(this.musicFade.OutStartVolume, 0f, t);
            }

            if (this.musicFade.Incoming != null)
            {
                this.musicFade.Incoming.Source.volume = Mathf.Lerp(this.musicFade.InStartVolume, 1f, t);
            }

            if (t >= 1f)
            {
                this.FinishMusicFade();
            }
        }

        private void TickSnapshotBlend(float delta)
        {
            if (!this.snapshotBlendActive)
            {
                return;
            }

            this.snapshotBlend.Advance(delta);
            this.ApplySnapshotBlend();
            if (this.snapshotBlend.IsComplete)
            {
                this.snapshotBlendActive = false;
            }
        }

        private void ApplySnapshotBlend()
        {
            var weight = this.snapshotBlend.Weight;
            this.mixer.TransitionToSnapshots(
                new[] { this.snapshotBlendFrom, this.snapshotBlendTo },
                new[] { 1f - weight, weight },
                0f);
        }

        private void ClearSnapshotBlend()
        {
            this.snapshotBlendActive = false;
            this.snapshotBlendFrom = null;
            this.snapshotBlendTo = null;
            this.snapshotBlend = default;
        }

        private void HardCutMusic(SoundCue cue)
        {
            this.FinishMusicFade();
            this.StopAllMusicVoices();
            if (cue != null)
            {
                this.Play(cue);
            }
        }

        private void FinishMusicFade()
        {
            if (!this.musicFade.Active)
            {
                return;
            }

            var outgoing = this.musicFade.Outgoing;
            var incoming = this.musicFade.Incoming;
            this.musicFade = default;

            if (outgoing != null && !ReferenceEquals(outgoing, incoming))
            {
                this.ReleaseVoice(outgoing);
            }

            if (incoming != null)
            {
                incoming.Source.volume = 1f;
            }
        }

        private void StopAllMusicVoices()
        {
            if (!this.voicesByBus.TryGetValue(AudioBus.Music, out var voices))
            {
                return;
            }

            for (var i = 0; i < voices.Count; i++)
            {
                this.ReleaseVoice(voices[i]);
            }
        }

        private void StartVoice(Voice voice, SoundCue cue, float volume)
        {
            AssignResource(voice.Source, cue.ResolvePlayResource());
            voice.Source.spatialBlend = 0f;
            voice.Source.volume = volume;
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

        private void ReleaseVoice(Voice voice)
        {
            if (voice == null)
            {
                return;
            }

            voice.Source.Stop();
            voice.Source.loop = false;
            voice.Source.volume = 1f;
            voice.Cue = null;
            voice.IsLooping = false;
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

        private Voice FindBusyMusicVoice(List<Voice> voices)
        {
            for (var i = 0; i < voices.Count; i++)
            {
                var voice = voices[i];
                if (IsVoiceBusy(voice))
                {
                    return voice;
                }
            }

            return null;
        }

        private Voice FindFreeMusicVoice(List<Voice> voices, Voice exclude)
        {
            for (var i = 0; i < voices.Count; i++)
            {
                var voice = voices[i];
                if (ReferenceEquals(voice, exclude))
                {
                    continue;
                }

                if (!IsVoiceBusy(voice))
                {
                    voice.Cue = null;
                    voice.IsLooping = false;
                    return voice;
                }
            }

            return null;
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

        private struct MusicFade
        {
            public bool Active;
            public Voice Outgoing;
            public Voice Incoming;
            public SoundCue IncomingCue;
            public float Duration;
            public float Elapsed;
            public float OutStartVolume;
            public float InStartVolume;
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

        /// <summary>
        /// Ticks Music crossfades on the AudioRoot. Bound by <see cref="AudioService"/>.
        /// </summary>
        private sealed class AudioFadeDriver : MonoBehaviour
        {
            private AudioService service;

            public void Bind(AudioService owner)
            {
                this.service = owner;
            }

            private void Update()
            {
                this.service?.TickFades(Time.unscaledDeltaTime);
            }
        }
    }
}

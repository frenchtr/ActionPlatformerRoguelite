using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio.Tests.EditMode
{
    public class AudioServiceTests
    {
        private AudioService service;
        private AudioClip clip;

        [SetUp]
        public void SetUp()
        {
            this.clip = AudioClip.Create("TestTone", 4410, 1, 44100, false);
            this.service = new AudioService(mixer: null);
        }

        [TearDown]
        public void TearDown()
        {
            this.service?.Dispose();
            if (this.clip != null)
            {
                Object.DestroyImmediate(this.clip);
            }
        }

        [Test]
        public void Play_BeforeInitialize_IsNoOp()
        {
            var cue = CreateCue(AudioBus.Sfx, voiceCap: 2, minInterval: 0f);
            Assert.DoesNotThrow(() => this.service.Play(cue));
            Assert.DoesNotThrow(() => this.service.Play(null));
            Object.DestroyImmediate(cue);
        }

        [Test]
        public void Initialize_BuildsExpectedPoolSizes()
        {
            this.service.Initialize();

            Assert.AreEqual(2, this.service.GetPoolSize(AudioBus.Music));
            Assert.AreEqual(1, this.service.GetPoolSize(AudioBus.Ambience));
            Assert.AreEqual(2, this.service.GetPoolSize(AudioBus.Stinger));
            Assert.AreEqual(16, this.service.GetPoolSize(AudioBus.Sfx));
            Assert.AreEqual(4, this.service.GetPoolSize(AudioBus.Ui));
        }

        [Test]
        public void Crossfade_HardCut_SwapsMusicCues()
        {
            this.service.Initialize();
            var a = CreateCue(AudioBus.Music, voiceCap: 1, minInterval: 0f);
            var b = CreateCue(AudioBus.Music, voiceCap: 1, minInterval: 0f);

            this.service.Play(a);
            this.service.Crossfade(b, durationSeconds: 0f);

            Assert.AreEqual(0, this.service.CountActiveVoices(a));
            Assert.AreEqual(1, this.service.CountActiveVoices(b));
            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
        }

        [Test]
        public void Crossfade_WithDuration_BlendsThenReleasesOutgoing()
        {
            this.service.Initialize();
            var a = CreateCue(AudioBus.Music, voiceCap: 1, minInterval: 0f);
            var b = CreateCue(AudioBus.Music, voiceCap: 1, minInterval: 0f);

            this.service.Play(a);
            this.service.Crossfade(b, durationSeconds: 1f);

            Assert.AreEqual(1, this.service.CountActiveVoices(a));
            Assert.AreEqual(1, this.service.CountActiveVoices(b));
            Assert.Less(this.service.GetVoiceVolume(b), 0.1f);

            this.service.TickFades(0.5f);
            Assert.Greater(this.service.GetVoiceVolume(b), 0.4f);
            Assert.Less(this.service.GetVoiceVolume(a), 0.6f);

            this.service.TickFades(0.5f);
            Assert.AreEqual(0, this.service.CountActiveVoices(a));
            Assert.AreEqual(1, this.service.CountActiveVoices(b));
            Assert.AreEqual(1f, this.service.GetVoiceVolume(b), 0.001f);

            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
        }

        [Test]
        public void Crossfade_NullCue_FadesOutMusic()
        {
            this.service.Initialize();
            var a = CreateCue(AudioBus.Music, voiceCap: 1, minInterval: 0f);
            this.service.Play(a);
            this.service.Crossfade(null, durationSeconds: 0.5f);
            this.service.TickFades(0.5f);

            Assert.AreEqual(0, this.service.CountActiveVoices(a));
            Object.DestroyImmediate(a);
        }

        [Test]
        public void Play_NullCueOrMissingResource_IsSilence()
        {
            this.service.Initialize();
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            SetField(cue, "bus", AudioBus.Sfx);

            Assert.DoesNotThrow(() => this.service.Play(null));
            Assert.DoesNotThrow(() => this.service.Play(cue));
            Assert.AreEqual(0, this.service.CountActiveVoices(cue));

            Object.DestroyImmediate(cue);
        }

        [Test]
        public void Play_RespectsMinInterval()
        {
            this.service.Initialize();
            var cue = CreateCue(AudioBus.Sfx, voiceCap: 8, minInterval: 10f);

            this.service.Play(cue);
            this.service.Play(cue);

            Assert.AreEqual(1, this.service.CountActiveVoices(cue));
            Object.DestroyImmediate(cue);
        }

        [Test]
        public void Play_RespectsVoiceCap_ByStealingOldestSameCue()
        {
            this.service.Initialize();
            var cue = CreateCue(AudioBus.Sfx, voiceCap: 2, minInterval: 0f);

            this.service.Play(cue);
            this.service.Play(cue);
            this.service.Play(cue);

            Assert.AreEqual(2, this.service.CountActiveVoices(cue));
            Object.DestroyImmediate(cue);
        }

        [Test]
        public void Stop_ReleasesLoopingBedVoice()
        {
            this.service.Initialize();
            var cue = CreateCue(AudioBus.Music, voiceCap: 1, minInterval: 0f);

            this.service.Play(cue);
            Assert.AreEqual(1, this.service.CountActiveVoices(cue));

            this.service.Stop(cue);
            Assert.AreEqual(0, this.service.CountActiveVoices(cue));
            Object.DestroyImmediate(cue);
        }

        [Test]
        public void SnapshotBlend_ReachesPaused_OnUnscaledTime()
        {
            var blend = new SnapshotBlend
            {
                Duration = DefaultAudioMixerContract.GetTransitionSeconds(
                    AudioSnapshotId.Gameplay,
                    AudioSnapshotId.Paused),
            };

            Assert.AreEqual(0.2f, blend.Duration);
            Assert.AreEqual(0f, blend.Weight);
            blend.Advance(0.1f);
            Assert.AreEqual(0.5f, blend.Weight, 0.0001f);
            Assert.IsFalse(blend.IsComplete);

            blend.Advance(0.1f);
            Assert.IsTrue(blend.IsComplete);
            Assert.AreEqual(1f, blend.Weight, 0.0001f);
        }

        [Test]
        public void TransitionToPaused_BlendsWhileScaledTimeIsFrozen()
        {
            const string MixerPath = "Assets/Runtime/Audio/DefaultAudioMixer.mixer";
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            Assert.IsNotNull(mixer);

            var snapshots = new Dictionary<AudioSnapshotId, AudioMixerSnapshot>();
            var assets = AssetDatabase.LoadAllAssetsAtPath(MixerPath);
            for (var i = 0; i < assets.Length; i++)
            {
                if (assets[i] is not AudioMixerSnapshot snapshot)
                {
                    continue;
                }

                if (snapshot.name == DefaultAudioMixerContract.GetSnapshotName(AudioSnapshotId.Gameplay))
                {
                    snapshots[AudioSnapshotId.Gameplay] = snapshot;
                }
                else if (snapshot.name == DefaultAudioMixerContract.GetSnapshotName(AudioSnapshotId.Paused))
                {
                    snapshots[AudioSnapshotId.Paused] = snapshot;
                }
            }

            Assert.IsTrue(snapshots.ContainsKey(AudioSnapshotId.Gameplay));
            Assert.IsTrue(snapshots.ContainsKey(AudioSnapshotId.Paused));

            this.service.Dispose();
            this.service = new AudioService(mixer, snapshots);
            this.service.Initialize();

            var previousScale = Time.timeScale;
            Time.timeScale = 0f;
            try
            {
                this.service.TransitionTo(AudioSnapshotId.Paused);

                Assert.AreEqual(AudioSnapshotId.Paused, this.service.CurrentSnapshot);
                Assert.IsTrue(this.service.SnapshotBlendActive);
                Assert.AreEqual(0f, this.service.SnapshotBlendWeight, 0.0001f);

                this.service.TickFades(0.1f);
                Assert.AreEqual(0.5f, this.service.SnapshotBlendWeight, 0.0001f);
                Assert.IsTrue(this.service.SnapshotBlendActive);

                this.service.TickFades(0.1f);
                Assert.IsFalse(this.service.SnapshotBlendActive);
                Assert.AreEqual(1f, this.service.SnapshotBlendWeight, 0.0001f);
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [Test]
        public void Dispose_AllowsReinitialize()
        {
            this.service.Initialize();
            this.service.Dispose();
            Assert.IsFalse(this.service.IsInitialized);

            Assert.DoesNotThrow(() => this.service.Initialize());
            Assert.IsTrue(this.service.IsInitialized);
            Assert.AreEqual(16, this.service.GetPoolSize(AudioBus.Sfx));
        }

        private SoundCue CreateCue(AudioBus bus, int voiceCap, float minInterval)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            SetField(cue, "bus", bus);
            SetField(cue, "resource", (AudioResource)this.clip);
            SetField(cue, "voiceCap", voiceCap);
            SetField(cue, "minInterval", minInterval);
            return cue;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            target.GetType()
                .GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(target, value);
        }
    }
}

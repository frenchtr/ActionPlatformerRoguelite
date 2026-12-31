using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Audio.Tests.EditMode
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
            Assert.AreEqual(2, this.service.GetPoolSize(AudioBus.Sfx));
            Assert.AreEqual(8, this.service.GetPoolSize(AudioBus.SfxImpact));
            Assert.AreEqual(4, this.service.GetPoolSize(AudioBus.SfxWhoosh));
            Assert.AreEqual(4, this.service.GetPoolSize(AudioBus.SfxFoley));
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
        public void PlayAt_IsSpatialAndIgnoresTheSharedInterval()
        {
            this.service.Initialize();
            var cue = CreateCue(AudioBus.Sfx, voiceCap: 2, minInterval: 10f);
            var first = new Vector3(4f, 1f, 0f);
            var second = new Vector3(-7f, 1f, 0f);

            this.service.PlayAt(cue, first);
            this.service.PlayAt(cue, second);

            Assert.AreEqual(2, this.service.CountActiveVoices(cue));
            var source = this.service.GetVoiceSource(cue);
            Assert.IsNotNull(source);
            Assert.AreEqual(first.x, source.transform.position.x, 0.001f);
            Assert.AreEqual(1f, source.spatialBlend, 0.001f);
            Assert.AreEqual(0f, source.dopplerLevel, 0.001f);
            Assert.AreEqual(18f, source.minDistance, 0.001f);
            Assert.AreEqual(45f, source.maxDistance, 0.001f);
            Assert.AreEqual(AudioRolloffMode.Linear, source.rolloffMode);

            var flatCue = CreateCue(AudioBus.Sfx, voiceCap: 1, minInterval: 0f);
            this.service.PlayAt(flatCue, second);
            var spatial = this.service.GetVoiceSource(flatCue);
            this.service.Play(flatCue);
            Assert.AreEqual(0f, spatial.spatialBlend, 0.001f);
            Assert.AreEqual(Vector3.zero, spatial.transform.localPosition);
            Object.DestroyImmediate(cue);
            Object.DestroyImmediate(flatCue);
        }

        [Test]
        public void Play_WithVolume_SetsTheVoiceAndClamps()
        {
            this.service.Initialize();
            var cue = CreateCue(AudioBus.Sfx, voiceCap: 1, minInterval: 0f);

            this.service.Play(cue, 0.35f);
            Assert.AreEqual(0.35f, this.service.GetVoiceVolume(cue), 0.001f);

            this.service.Play(cue, 2f);
            Assert.AreEqual(1f, this.service.GetVoiceVolume(cue), 0.001f);

            Object.DestroyImmediate(cue);
        }

        [Test]
        public void Play_VolumeDb_ScalesTheRequestedVolume()
        {
            this.service.Initialize();
            var cue = CreateCue(AudioBus.SfxImpact, voiceCap: 1, minInterval: 0f);
            SetField(cue, "volumeDb", -6f);

            this.service.Play(cue, 1f);

            Assert.AreEqual(Mathf.Pow(10f, -6f / 20f), this.service.GetVoiceVolume(cue), 0.001f);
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
        public void Initialize_RunsMixerInUnscaledTime_SoPauseCanReachThePausedSnapshot()
        {
            const string MixerPath = "Assets/Runtime/Content/Audio/DefaultAudioMixer.mixer";
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            Assert.IsNotNull(mixer);
            AssertHasGroup(mixer, "Impacts");
            AssertHasGroup(mixer, "Whooshes");
            AssertHasGroup(mixer, "Foley");
            AssertHasGroup(mixer, "SFX Trim");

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

            var previousMode = mixer.updateMode;
            var previousScale = UnityEngine.Time.timeScale;
            this.service.Dispose();
            this.service = new AudioService(mixer, snapshots);
            try
            {
                UnityEngine.Time.timeScale = 0f;
                this.service.Initialize();

                Assert.AreEqual(AudioMixerUpdateMode.UnscaledTime, mixer.updateMode);

                this.service.TransitionTo(AudioSnapshotId.Paused);
                Assert.AreEqual(AudioSnapshotId.Paused, this.service.CurrentSnapshot);
            }
            finally
            {
                snapshots[AudioSnapshotId.Gameplay].TransitionTo(0f);
                mixer.updateMode = previousMode;
                UnityEngine.Time.timeScale = previousScale;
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
            Assert.AreEqual(2, this.service.GetPoolSize(AudioBus.Sfx));
            Assert.AreEqual(8, this.service.GetPoolSize(AudioBus.SfxImpact));
            Assert.AreEqual(4, this.service.GetPoolSize(AudioBus.SfxWhoosh));
            Assert.AreEqual(4, this.service.GetPoolSize(AudioBus.SfxFoley));
        }

        private static void AssertHasGroup(AudioMixer mixer, string name)
        {
            var matches = mixer.FindMatchingGroups(name);
            Assert.IsNotNull(matches, name);
            var found = false;
            for (var i = 0; i < matches.Length; i++)
            {
                if (matches[i] != null && matches[i].name == name)
                {
                    found = true;
                    break;
                }
            }

            Assert.IsTrue(found, name);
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

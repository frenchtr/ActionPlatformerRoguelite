using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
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

            Assert.AreEqual(1, this.service.GetPoolSize(AudioBus.Music));
            Assert.AreEqual(1, this.service.GetPoolSize(AudioBus.Ambience));
            Assert.AreEqual(2, this.service.GetPoolSize(AudioBus.Stinger));
            Assert.AreEqual(16, this.service.GetPoolSize(AudioBus.Sfx));
            Assert.AreEqual(4, this.service.GetPoolSize(AudioBus.Ui));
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

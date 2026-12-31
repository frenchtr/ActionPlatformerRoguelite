using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Audio.Tests.EditMode
{
    public class ScriptableAudioServiceTests
    {
        private ScriptableAudioService service;

        [SetUp]
        public void SetUp()
        {
            this.service = ScriptableObject.CreateInstance<ScriptableAudioService>();
        }

        [TearDown]
        public void TearDown()
        {
            this.service.Dispose();
            Object.DestroyImmediate(this.service);
        }

        [Test]
        public void Methods_BeforeInitialize_AreNoOps()
        {
            Assert.DoesNotThrow(() => this.service.Play(null));
            Assert.DoesNotThrow(() => this.service.Stop(null));
            Assert.DoesNotThrow(() => this.service.Crossfade(null, 1f));
            Assert.DoesNotThrow(() => this.service.TransitionTo(AudioSnapshotId.Paused));
            Assert.DoesNotThrow(() => this.service.SetBusVolume(AudioBus.Master, 0.5f));
        }

        [Test]
        public void InitializeAndDispose_DoNotThrow_WithoutMixer()
        {
            Assert.DoesNotThrow(() => this.service.Initialize());
            Assert.DoesNotThrow(() => this.service.Dispose());
            Assert.DoesNotThrow(() => this.service.Play(null));
        }

        [Test]
        public void Initialize_AppliesTheSavedPlayerVolumes()
        {
            var store = new MemoryStore(new PlayerAudioSettings(0.25f, 0.5f, 0.75f, 0f));
            this.service.SettingsStore = store;

            this.service.Initialize();

            Assert.That(store.LoadCount, Is.EqualTo(1));
            Assert.That(store.LastLoaded.Sfx, Is.EqualTo(0f));
        }

        private sealed class MemoryStore : IPlayerAudioSettingsStore
        {
            private readonly PlayerAudioSettings settings;

            public MemoryStore(PlayerAudioSettings settings)
            {
                this.settings = settings;
            }

            public int LoadCount { get; private set; }

            public PlayerAudioSettings LastLoaded { get; private set; }

            public PlayerAudioSettings Load()
            {
                this.LoadCount++;
                this.LastLoaded = this.settings;
                return this.settings;
            }

            public void Save(PlayerAudioSettings settings)
            {
            }
        }
    }
}

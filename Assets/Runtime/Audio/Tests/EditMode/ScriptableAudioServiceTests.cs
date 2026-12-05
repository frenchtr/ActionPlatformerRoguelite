using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio.Tests.EditMode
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
    }
}

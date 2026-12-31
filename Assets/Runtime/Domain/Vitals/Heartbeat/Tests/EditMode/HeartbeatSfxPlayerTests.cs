using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Heartbeat;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class HeartbeatSfxPlayerTests
    {
        private SignalBus bus;

        private FakeAudio audio;

        private SoundCue inCue;

        private SoundCue outCue;

        private HeartbeatSfxPlayer player;

        [SetUp]
        public void SetUp()
        {
            this.bus = new SignalBus();
            this.audio = new FakeAudio();
            this.inCue = ScriptableObject.CreateInstance<SoundCue>();
            this.outCue = ScriptableObject.CreateInstance<SoundCue>();
            this.player = new HeartbeatSfxPlayer(this.audio, this.bus, this.inCue, this.outCue);
        }

        [TearDown]
        public void TearDown()
        {
            this.player?.Dispose();
            if (this.inCue != null)
            {
                Object.DestroyImmediate(this.inCue);
            }

            if (this.outCue != null)
            {
                Object.DestroyImmediate(this.outCue);
            }
        }

        [Test]
        public void InBeat_PlaysTheInCueAtTheBeatVolume()
        {
            this.bus.Publish(new HeartbeatBeatSignal
            {
                Beat = HeartbeatBeat.In,
                Volume = 0.4f,
            });

            Assert.That(this.audio.Cue, Is.SameAs(this.inCue));
            Assert.That(this.audio.Volume, Is.EqualTo(0.4f).Within(0.0001f));
        }

        [Test]
        public void OutBeat_PlaysTheOutCue()
        {
            this.bus.Publish(new HeartbeatBeatSignal
            {
                Beat = HeartbeatBeat.Out,
                Volume = 0.8f,
            });

            Assert.That(this.audio.Cue, Is.SameAs(this.outCue));
            Assert.That(this.audio.Volume, Is.EqualTo(0.8f).Within(0.0001f));
        }

        [Test]
        public void SilentBeat_PlaysNothing()
        {
            this.bus.Publish(new HeartbeatBeatSignal
            {
                Beat = HeartbeatBeat.In,
                Volume = 0f,
            });

            Assert.That(this.audio.Plays, Is.EqualTo(0));
        }

        [Test]
        public void Dispose_StopsListening()
        {
            this.player.Dispose();
            this.player = null;

            this.bus.Publish(new HeartbeatBeatSignal
            {
                Beat = HeartbeatBeat.In,
                Volume = 1f,
            });

            Assert.That(this.audio.Plays, Is.EqualTo(0));
        }

        private sealed class FakeAudio : IAudioService
        {
            public SoundCue Cue { get; private set; }

            public float Volume { get; private set; }

            public int Plays { get; private set; }

            public void Play(SoundCue cue)
            {
                this.Play(cue, 1f);
            }

            public void Play(SoundCue cue, float volume)
            {
                this.Cue = cue;
                this.Volume = volume;
                this.Plays++;
            }

            public void PlayAt(SoundCue cue, Vector3 worldPosition)
            {
            }

            public void Stop(SoundCue cue)
            {
            }

            public void Crossfade(SoundCue cue, float durationSeconds)
            {
            }

            public void TransitionTo(AudioSnapshotId snapshot)
            {
            }

            public void SetBusVolume(AudioBus bus, float linear01)
            {
            }
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio.Tests.EditMode
{
    public class GameplayAudioDirectorTests
    {
        private GameObject host;
        private GameplayAudioDirector director;
        private SignalBus bus;
        private FakeAudioService audio;

        [SetUp]
        public void SetUp()
        {
            this.host = new GameObject("AudioDirectorHost");
            this.director = this.host.AddComponent<GameplayAudioDirector>();
            this.bus = new SignalBus();
            this.audio = new FakeAudioService();
            this.director.Bind(this.audio, this.bus);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(this.host);
        }

        [Test]
        public void BossStarted_TransitionsAndPlaysStinger()
        {
            var sting = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "bossStarted", sting);

            this.bus.Publish(new BossEncounterStartedSignal { RoomId = "BossRoom" });

            Assert.AreEqual(AudioSnapshotId.Boss, this.audio.LastSnapshot);
            CollectionAssert.AreEqual(new[] { sting }, this.audio.Played);
            Object.DestroyImmediate(sting);
        }

        [Test]
        public void RunEnded_Victory_UsesVictoryStingerAndRunEndMix()
        {
            var death = ScriptableObject.CreateInstance<SoundCue>();
            var victory = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "runDeathStinger", death);
            SetPrivate(this.director, "runVictoryStinger", victory);

            this.bus.Publish(new RunEndedSignal { Outcome = RunOutcome.Victory });

            Assert.AreEqual(AudioSnapshotId.RunEnd, this.audio.LastSnapshot);
            CollectionAssert.AreEqual(new[] { victory }, this.audio.Played);
            Object.DestroyImmediate(death);
            Object.DestroyImmediate(victory);
        }

        [Test]
        public void LevelUp_TransitionsToPaused_UnlessRunEndActive()
        {
            var chime = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "levelUpChime", chime);

            this.bus.Publish(new LevelUpSignal { PreviousLevel = 1, NewLevel = 2 });
            Assert.AreEqual(AudioSnapshotId.Paused, this.audio.LastSnapshot);

            this.bus.Publish(new RunEndedSignal { Outcome = RunOutcome.Death });
            this.bus.Publish(new LevelUpSignal { PreviousLevel = 2, NewLevel = 3 });

            Assert.AreEqual(AudioSnapshotId.RunEnd, this.audio.LastSnapshot);
            Object.DestroyImmediate(chime);
        }

        [Test]
        public void RoomEntered_AfterBoss_RestoresGameplay()
        {
            this.bus.Publish(new BossEncounterStartedSignal { RoomId = "BossRoom" });
            this.audio.Played.Clear();

            this.bus.Publish(new RoomEnteredSignal());

            Assert.AreEqual(AudioSnapshotId.Gameplay, this.audio.LastSnapshot);
            Assert.IsEmpty(this.audio.Played);
        }

        [Test]
        public void RoomCleared_PlaysAssignedCue()
        {
            var clear = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "roomCleared", clear);

            this.bus.Publish(new RoomClearedSignal { RoomId = "Horde" });

            CollectionAssert.AreEqual(new[] { clear }, this.audio.Played);
            Object.DestroyImmediate(clear);
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            target.GetType()
                .GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(target, value);
        }

        private sealed class FakeAudioService : IAudioService
        {
            public List<SoundCue> Played { get; } = new();

            public AudioSnapshotId? LastSnapshot { get; set; }

            public void Play(SoundCue cue) => this.Played.Add(cue);

            public void Stop(SoundCue cue)
            {
            }

            public void TransitionTo(AudioSnapshotId snapshot) => this.LastSnapshot = snapshot;

            public void SetBusVolume(AudioBus bus, float linear01)
            {
            }
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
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
        private GameObject playerGo;
        private GameplayAudioDirector director;
        private SignalBus bus;
        private FakeAudioService audio;
        private FakePlayerService players;
        private HealthBehaviour playerHealth;

        [SetUp]
        public void SetUp()
        {
            this.host = new GameObject("AudioDirectorHost");
            this.director = this.host.AddComponent<GameplayAudioDirector>();
            this.bus = new SignalBus();
            this.audio = new FakeAudioService();
            this.players = new FakePlayerService();

            this.playerGo = new GameObject("Player");
            this.playerHealth = this.playerGo.AddComponent<HealthBehaviour>();
            this.players.Player = new FakePlayer(this.playerHealth);

            this.director.Bind(this.audio, this.bus, this.players);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(this.host);
            Object.DestroyImmediate(this.playerGo);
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

        [Test]
        public void Damaged_PrefersPlayerHurtOverHitConfirm()
        {
            var hurt = ScriptableObject.CreateInstance<SoundCue>();
            var confirm = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "playerHurt", hurt);
            SetPrivate(this.director, "hitConfirm", confirm);

            this.bus.Publish(new DamagedSignal
            {
                Source = this.playerGo.AddComponent<AttackModule>(),
                Target = this.playerHealth,
                Amount = 5f,
            });

            CollectionAssert.AreEqual(new[] { hurt }, this.audio.Played);
            Object.DestroyImmediate(hurt);
            Object.DestroyImmediate(confirm);
        }

        [Test]
        public void Damaged_PlayerSourceOnEnemy_PlaysHitConfirm()
        {
            var confirm = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "hitConfirm", confirm);
            var enemy = new GameObject("Enemy");
            var enemyHealth = enemy.AddComponent<HealthBehaviour>();

            try
            {
                this.bus.Publish(new DamagedSignal
                {
                    Source = this.playerGo.AddComponent<AttackModule>(),
                    Target = enemyHealth,
                    Amount = 5f,
                });

                CollectionAssert.AreEqual(new[] { confirm }, this.audio.Played);
            }
            finally
            {
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(confirm);
            }
        }

        [Test]
        public void Died_RoutesPlayerAndEnemyCues()
        {
            var playerDeath = ScriptableObject.CreateInstance<SoundCue>();
            var enemyDeath = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "playerDeath", playerDeath);
            SetPrivate(this.director, "enemyDeath", enemyDeath);

            this.bus.Publish(new DiedSignal { Target = this.playerHealth });
            Assert.AreEqual(playerDeath, this.audio.Played[0]);

            var enemy = new GameObject("Enemy");
            var enemyHealth = enemy.AddComponent<HealthBehaviour>();
            try
            {
                this.bus.Publish(new DiedSignal { Target = enemyHealth });
                Assert.AreEqual(enemyDeath, this.audio.Played[1]);
            }
            finally
            {
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(playerDeath);
                Object.DestroyImmediate(enemyDeath);
            }
        }

        [Test]
        public void EnemyAttackPhase_TelegraphAndSlamImpact()
        {
            var telegraph = ScriptableObject.CreateInstance<SoundCue>();
            var slam = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "enemyTelegraph", telegraph);
            SetPrivate(this.director, "impactSlam", slam);

            this.bus.Publish(new EnemyAttackPhaseSignal
            {
                MoveId = CombatMoveId.LeapSlam,
                Phase = AttackExecutionPhase.Telegraph,
            });
            this.bus.Publish(new EnemyAttackPhaseSignal
            {
                MoveId = CombatMoveId.LeapSlam,
                Phase = AttackExecutionPhase.Active,
            });

            CollectionAssert.AreEqual(new[] { telegraph, slam }, this.audio.Played);
            Object.DestroyImmediate(telegraph);
            Object.DestroyImmediate(slam);
        }

        [Test]
        public void AbilityCast_PlaysAssignedCue()
        {
            var cast = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "abilityCast", cast);

            this.bus.Publish(new AbilityCastSignal());

            CollectionAssert.AreEqual(new[] { cast }, this.audio.Played);
            Object.DestroyImmediate(cast);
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

        private sealed class FakePlayerService : IPlayerService
        {
            public IPlayer Player { get; set; }
        }

        private sealed class FakePlayer : IPlayer
        {
            public FakePlayer(HealthBehaviour health)
            {
                this.Health = health;
            }

            public Transform Root => this.Health.transform;

            public HealthBehaviour Health { get; }

            public OfferingHostBehaviour OfferingHost => null;

            public GoldWalletBehaviour GoldWallet => null;
        }
    }
}

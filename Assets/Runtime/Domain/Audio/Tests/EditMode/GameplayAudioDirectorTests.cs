using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.HUD.InteractPrompt;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.InteractPrompt;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Audio.Tests.EditMode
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
            var bed = ScriptableObject.CreateInstance<SoundCue>();
            var music = ScriptableObject.CreateInstance<SoundCue>();
            var musicClip = AudioClip.Create("BossStartTone", 4410, 1, 44100, false);
            SetPrivate(music, "bus", AudioBus.Music);
            SetPrivate(music, "resource", (UnityEngine.Audio.AudioResource)musicClip);
            SetPrivate(this.director, "bossStarted", sting);
            SetPrivate(this.director, "bossBed", bed);
            SetPrivate(this.director, "bossMusic", music);

            this.bus.Publish(new BossEncounterStartedSignal { RoomId = "BossRoom" });

            Assert.AreEqual(AudioSnapshotId.Boss, this.audio.LastSnapshot);
            CollectionAssert.AreEqual(new[] { sting, bed, music }, this.audio.Played);
            Object.DestroyImmediate(sting);
            Object.DestroyImmediate(bed);
            Object.DestroyImmediate(music);
            Object.DestroyImmediate(musicClip);
        }

        [Test]
        public void BossStarted_AfterEncounterMusic_HardCutsToBossMusic()
        {
            var encounter = ScriptableObject.CreateInstance<SoundCue>();
            var bossMusic = ScriptableObject.CreateInstance<SoundCue>();
            var sting = ScriptableObject.CreateInstance<SoundCue>();
            var bed = ScriptableObject.CreateInstance<SoundCue>();
            var encounterClip = AudioClip.Create("EncounterTone", 4410, 1, 44100, false);
            var bossClip = AudioClip.Create("BossTone", 4410, 1, 44100, false);
            SetPrivate(encounter, "bus", AudioBus.Music);
            SetPrivate(encounter, "resource", (UnityEngine.Audio.AudioResource)encounterClip);
            SetPrivate(bossMusic, "bus", AudioBus.Music);
            SetPrivate(bossMusic, "resource", (UnityEngine.Audio.AudioResource)bossClip);
            SetPrivate(this.director, "encounterMusic", encounter);
            SetPrivate(this.director, "bossMusic", bossMusic);
            SetPrivate(this.director, "bossStarted", sting);
            SetPrivate(this.director, "bossBed", bed);
            SetPrivate(this.director, "musicCrossfadeSeconds", 1.5f);

            var roomGo = new GameObject("HordeRoom");
            var room = roomGo.AddComponent<Rooms.Room>();
            room.Configure(RoomType.Horde, "Horde");
            try
            {
                this.bus.Publish(new RoomEnteredSignal { Room = room });
                this.audio.Played.Clear();
                this.audio.Stopped.Clear();
                this.audio.Crossfades.Clear();

                this.bus.Publish(new BossEncounterStartedSignal { RoomId = "BossRoom" });

                Assert.AreEqual(AudioSnapshotId.Boss, this.audio.LastSnapshot);
                CollectionAssert.Contains(this.audio.Stopped, encounter);
                CollectionAssert.Contains(this.audio.Played, bossMusic);
                CollectionAssert.DoesNotContain(this.audio.Played, encounter);
                Assert.IsEmpty(
                    this.audio.Crossfades,
                    "Boss start must hard-cut to boss Music, not crossfade the encounter bed");
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(encounter);
                Object.DestroyImmediate(bossMusic);
                Object.DestroyImmediate(sting);
                Object.DestroyImmediate(bed);
                Object.DestroyImmediate(encounterClip);
                Object.DestroyImmediate(bossClip);
            }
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
        public void VictoryFanfare_PlaysRunVictory_AndVictoryRunEndDoesNotReplayIt()
        {
            var victory = ScriptableObject.CreateInstance<SoundCue>();
            var death = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "runVictoryStinger", victory);
            SetPrivate(this.director, "runDeathStinger", death);

            this.bus.Publish(new BossVictoryFanfareRequestedSignal
            {
                Request = new BossVictoryFanfareRequest(),
            });

            CollectionAssert.AreEqual(new[] { victory }, this.audio.Played);

            this.audio.Played.Clear();
            this.bus.Publish(new RunEndedSignal { Outcome = RunOutcome.Victory });

            Assert.AreEqual(AudioSnapshotId.RunEnd, this.audio.LastSnapshot);
            Assert.IsEmpty(this.audio.Played);

            this.bus.Publish(new RunEndedSignal { Outcome = RunOutcome.Victory });

            CollectionAssert.AreEqual(new[] { victory }, this.audio.Played);

            this.audio.Played.Clear();
            this.bus.Publish(new BossVictoryFanfareRequestedSignal
            {
                Request = new BossVictoryFanfareRequest(),
            });
            this.audio.Played.Clear();
            this.bus.Publish(new RunEndedSignal { Outcome = RunOutcome.Death });

            CollectionAssert.AreEqual(new[] { death }, this.audio.Played);
            Object.DestroyImmediate(victory);
            Object.DestroyImmediate(death);
        }

        [Test]
        public void EliteVictoryFanfare_PlaysEliteCue_AndVictoryRunEndStillPlaysRunVictory()
        {
            var elite = ScriptableObject.CreateInstance<SoundCue>();
            var victory = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "eliteVictoryStinger", elite);
            SetPrivate(this.director, "runVictoryStinger", victory);

            this.bus.Publish(new EliteVictoryFanfareRequestedSignal
            {
                Request = new EliteVictoryFanfareRequest(),
            });

            CollectionAssert.AreEqual(new[] { elite }, this.audio.Played);

            this.audio.Played.Clear();
            this.bus.Publish(new RunEndedSignal { Outcome = RunOutcome.Victory });

            Assert.AreEqual(AudioSnapshotId.RunEnd, this.audio.LastSnapshot);
            CollectionAssert.AreEqual(new[] { victory }, this.audio.Played);
            Object.DestroyImmediate(elite);
            Object.DestroyImmediate(victory);
        }

        [Test]
        public void RunEnded_Death_ThenHubChromeAvailable_RestoresHubMusic()
        {
            var death = ScriptableObject.CreateInstance<SoundCue>();
            var hubMusic = ScriptableObject.CreateInstance<SoundCue>();
            var clip = AudioClip.Create("HubRestartTone", 4410, 1, 44100, false);
            SetPrivate(death, "bus", AudioBus.Stinger);
            SetPrivate(hubMusic, "bus", AudioBus.Music);
            SetPrivate(hubMusic, "resource", (UnityEngine.Audio.AudioResource)clip);
            SetPrivate(this.director, "runDeathStinger", death);
            SetPrivate(this.director, "hubMusic", hubMusic);

            this.bus.Publish(new RunEndedSignal { Outcome = RunOutcome.Death });
            this.audio.Played.Clear();
            this.audio.Stopped.Clear();

            this.bus.Publish(new HubChromeAvailabilityChangedSignal { IsAvailable = true });

            Assert.AreEqual(AudioSnapshotId.Gameplay, this.audio.LastSnapshot);
            CollectionAssert.AreEqual(new[] { hubMusic }, this.audio.Played);

            Object.DestroyImmediate(death);
            Object.DestroyImmediate(hubMusic);
            Object.DestroyImmediate(clip);
        }

        [Test]
        public void RunEnded_Death_ThenRoomEnteredHorde_PlaysEncounterMusicAgain()
        {
            var death = ScriptableObject.CreateInstance<SoundCue>();
            var dungeon = ScriptableObject.CreateInstance<SoundCue>();
            var encounter = ScriptableObject.CreateInstance<SoundCue>();
            var clip = AudioClip.Create("EncounterRestartTone", 4410, 1, 44100, false);
            SetPrivate(death, "bus", AudioBus.Stinger);
            SetPrivate(encounter, "bus", AudioBus.Music);
            SetPrivate(encounter, "resource", (UnityEngine.Audio.AudioResource)clip);
            SetPrivate(this.director, "runDeathStinger", death);
            SetPrivate(this.director, "dungeonBed", dungeon);
            SetPrivate(this.director, "encounterMusic", encounter);

            this.bus.Publish(new RunEndedSignal { Outcome = RunOutcome.Death });
            this.audio.Played.Clear();
            this.audio.Stopped.Clear();

            var roomGo = new GameObject("HordeAfterDeath");
            var room = roomGo.AddComponent<Rooms.Room>();
            room.Configure(RoomType.Horde, "Horde2");
            try
            {
                this.bus.Publish(new RoomEnteredSignal { Room = room });

                Assert.AreEqual(AudioSnapshotId.Gameplay, this.audio.LastSnapshot);
                CollectionAssert.AreEqual(new[] { dungeon, encounter }, this.audio.Played);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(death);
                Object.DestroyImmediate(dungeon);
                Object.DestroyImmediate(encounter);
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void LevelUp_PlaysChime_WithoutChangingSnapshot()
        {
            var chime = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "levelUpChime", chime);

            this.bus.Publish(new LevelUpSignal { PreviousLevel = 1, NewLevel = 2 });

            Assert.IsNull(this.audio.LastSnapshot);
            CollectionAssert.AreEqual(new[] { chime }, this.audio.Played);
            Object.DestroyImmediate(chime);
        }

        [Test]
        public void RoomEntered_AfterBoss_RestoresGameplayAndPlaysDungeonBed()
        {
            var boss = ScriptableObject.CreateInstance<SoundCue>();
            var dungeon = ScriptableObject.CreateInstance<SoundCue>();
            var music = ScriptableObject.CreateInstance<SoundCue>();
            var musicClip = AudioClip.Create("BossRestoreTone", 4410, 1, 44100, false);
            SetPrivate(music, "bus", AudioBus.Music);
            SetPrivate(music, "resource", (UnityEngine.Audio.AudioResource)musicClip);
            SetPrivate(this.director, "bossBed", boss);
            SetPrivate(this.director, "dungeonBed", dungeon);
            SetPrivate(this.director, "bossMusic", music);
            this.bus.Publish(new BossEncounterStartedSignal { RoomId = "BossRoom" });
            this.audio.Played.Clear();
            this.audio.Stopped.Clear();

            this.bus.Publish(new RoomEnteredSignal());

            Assert.AreEqual(AudioSnapshotId.Gameplay, this.audio.LastSnapshot);
            CollectionAssert.AreEqual(new[] { dungeon }, this.audio.Played);
            CollectionAssert.AreEqual(new[] { boss, music }, this.audio.Stopped);
            Object.DestroyImmediate(boss);
            Object.DestroyImmediate(dungeon);
            Object.DestroyImmediate(music);
            Object.DestroyImmediate(musicClip);
        }

        [Test]
        public void RoomEntered_Hub_WithHubMusicClip_PlaysMusicAndStopsAmbience()
        {
            var hubBed = ScriptableObject.CreateInstance<SoundCue>();
            var hubMusic = ScriptableObject.CreateInstance<SoundCue>();
            var clip = AudioClip.Create("HubMusicTone", 4410, 1, 44100, false);
            SetPrivate(hubMusic, "bus", AudioBus.Music);
            SetPrivate(hubMusic, "resource", (UnityEngine.Audio.AudioResource)clip);
            SetPrivate(this.director, "hubBed", hubBed);
            SetPrivate(this.director, "hubMusic", hubMusic);

            var roomGo = new GameObject("HubRoom");
            var room = roomGo.AddComponent<Rooms.Room>();
            room.Configure(RoomType.Home, "Hub");
            try
            {
                this.bus.Publish(new RoomEnteredSignal { Room = room });

                CollectionAssert.AreEqual(new[] { hubMusic }, this.audio.Played);
                Assert.IsEmpty(this.audio.Stopped);
                Assert.IsEmpty(this.audio.Crossfades);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(hubBed);
                Object.DestroyImmediate(hubMusic);
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void RoomEntered_Hub_WithoutMusicClip_FallsBackToHubAmbience()
        {
            var hubBed = ScriptableObject.CreateInstance<SoundCue>();
            var hubMusic = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(hubMusic, "bus", AudioBus.Music);
            SetPrivate(this.director, "hubBed", hubBed);
            SetPrivate(this.director, "hubMusic", hubMusic);

            var roomGo = new GameObject("HubRoom");
            var room = roomGo.AddComponent<Rooms.Room>();
            room.Configure(RoomType.Home, "Hub");
            try
            {
                this.bus.Publish(new RoomEnteredSignal { Room = room });

                CollectionAssert.AreEqual(new[] { hubBed }, this.audio.Played);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(hubBed);
                Object.DestroyImmediate(hubMusic);
            }
        }

        [Test]
        public void RoomApproach_CrossfadesEncounterMusic()
        {
            var encounter = ScriptableObject.CreateInstance<SoundCue>();
            var clip = AudioClip.Create("EncounterTone", 4410, 1, 44100, false);
            SetPrivate(encounter, "bus", AudioBus.Music);
            SetPrivate(encounter, "resource", (UnityEngine.Audio.AudioResource)clip);
            SetPrivate(this.director, "encounterMusic", encounter);
            SetPrivate(this.director, "musicCrossfadeSeconds", 1.5f);

            try
            {
                this.bus.Publish(new RoomApproachSignal { RoomType = RoomType.Horde });

                Assert.AreEqual(1, this.audio.Crossfades.Count);
                Assert.AreEqual(encounter, this.audio.Crossfades[0].Cue);
                Assert.AreEqual(1.5f, this.audio.Crossfades[0].Duration);
            }
            finally
            {
                Object.DestroyImmediate(encounter);
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void RoomEntered_Shop_WithCalmMusicClip_PlaysShopBedAndCalmMusic()
        {
            var shopBed = ScriptableObject.CreateInstance<SoundCue>();
            var calmMusic = ScriptableObject.CreateInstance<SoundCue>();
            var clip = AudioClip.Create("CalmMusicTone", 4410, 1, 44100, false);
            SetPrivate(calmMusic, "bus", AudioBus.Music);
            SetPrivate(calmMusic, "resource", (UnityEngine.Audio.AudioResource)clip);
            SetPrivate(this.director, "shopBed", shopBed);
            SetPrivate(this.director, "calmMusic", calmMusic);

            var roomGo = new GameObject("ShopRoom");
            var room = roomGo.AddComponent<Rooms.Room>();
            room.Configure(RoomType.Shop, "Shop");
            try
            {
                this.bus.Publish(new RoomEnteredSignal { Room = room });

                CollectionAssert.AreEqual(new[] { shopBed, calmMusic }, this.audio.Played);
                Assert.IsEmpty(this.audio.Crossfades);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(shopBed);
                Object.DestroyImmediate(calmMusic);
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void RoomEntered_Event_WithCalmMusicClip_PlaysDungeonBedAndCalmMusic()
        {
            var dungeon = ScriptableObject.CreateInstance<SoundCue>();
            var calmMusic = ScriptableObject.CreateInstance<SoundCue>();
            var clip = AudioClip.Create("EventCalmTone", 4410, 1, 44100, false);
            SetPrivate(calmMusic, "bus", AudioBus.Music);
            SetPrivate(calmMusic, "resource", (UnityEngine.Audio.AudioResource)clip);
            SetPrivate(this.director, "dungeonBed", dungeon);
            SetPrivate(this.director, "calmMusic", calmMusic);

            var roomGo = new GameObject("EventRoom");
            var room = roomGo.AddComponent<Rooms.Room>();
            room.Configure(RoomType.Event, "Event");
            try
            {
                this.bus.Publish(new RoomEnteredSignal { Room = room });

                CollectionAssert.AreEqual(new[] { dungeon, calmMusic }, this.audio.Played);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(dungeon);
                Object.DestroyImmediate(calmMusic);
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void RoomApproach_CrossfadesCalmMusicForShop()
        {
            var calmMusic = ScriptableObject.CreateInstance<SoundCue>();
            var clip = AudioClip.Create("ShopApproachCalm", 4410, 1, 44100, false);
            SetPrivate(calmMusic, "bus", AudioBus.Music);
            SetPrivate(calmMusic, "resource", (UnityEngine.Audio.AudioResource)clip);
            SetPrivate(this.director, "calmMusic", calmMusic);
            SetPrivate(this.director, "musicCrossfadeSeconds", 1.5f);

            try
            {
                this.bus.Publish(new RoomApproachSignal { RoomType = RoomType.Shop });

                Assert.AreEqual(1, this.audio.Crossfades.Count);
                Assert.AreEqual(calmMusic, this.audio.Crossfades[0].Cue);
                Assert.AreEqual(1.5f, this.audio.Crossfades[0].Duration);
            }
            finally
            {
                Object.DestroyImmediate(calmMusic);
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void RoomEntered_Horde_WithEncounterMusicClip_PlaysDungeonBedAndEncounterMusic()
        {
            var dungeon = ScriptableObject.CreateInstance<SoundCue>();
            var encounter = ScriptableObject.CreateInstance<SoundCue>();
            var clip = AudioClip.Create("EncounterTone", 4410, 1, 44100, false);
            SetPrivate(encounter, "bus", AudioBus.Music);
            SetPrivate(encounter, "resource", (UnityEngine.Audio.AudioResource)clip);
            SetPrivate(this.director, "dungeonBed", dungeon);
            SetPrivate(this.director, "encounterMusic", encounter);

            var roomGo = new GameObject("HordeRoom");
            var room = roomGo.AddComponent<Rooms.Room>();
            room.Configure(RoomType.Horde, "Horde");
            try
            {
                this.bus.Publish(new RoomEnteredSignal { Room = room });

                CollectionAssert.AreEqual(new[] { dungeon, encounter }, this.audio.Played);
                Assert.IsEmpty(this.audio.Crossfades);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(dungeon);
                Object.DestroyImmediate(encounter);
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void RoomEntered_Horde_WithoutEncounterMusicClip_PlaysDungeonBedOnly()
        {
            var dungeon = ScriptableObject.CreateInstance<SoundCue>();
            var encounter = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(encounter, "bus", AudioBus.Music);
            SetPrivate(this.director, "dungeonBed", dungeon);
            SetPrivate(this.director, "encounterMusic", encounter);

            var roomGo = new GameObject("HordeRoom");
            var room = roomGo.AddComponent<Rooms.Room>();
            room.Configure(RoomType.Horde, "Horde");
            try
            {
                this.bus.Publish(new RoomEnteredSignal { Room = room });

                CollectionAssert.AreEqual(new[] { dungeon }, this.audio.Played);
                Assert.IsEmpty(this.audio.Crossfades);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(dungeon);
                Object.DestroyImmediate(encounter);
            }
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
        public void RoomCleared_WhenFanfareSuppressed_DoesNotPlay()
        {
            var clear = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "roomCleared", clear);

            this.bus.Publish(new RoomClearedSignal
            {
                RoomId = "Boss",
                SuppressClearFanfare = true,
            });

            Assert.IsEmpty(this.audio.Played);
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
                Source = this.playerGo.AddComponent<WeaponModule>(),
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
                    Source = this.playerGo.AddComponent<WeaponModule>(),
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
        public void EnemyAttackPhase_MeleeSlash_UsesImpactSlashNotPlayerSwing()
        {
            var telegraph = ScriptableObject.CreateInstance<SoundCue>();
            var impactSlash = ScriptableObject.CreateInstance<SoundCue>();
            var playerSwingStandIn = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "enemyTelegraph", telegraph);
            SetPrivate(this.director, "impactSlash", impactSlash);

            this.bus.Publish(new EnemyAttackPhaseSignal
            {
                MoveId = CombatMoveId.MeleeSlash,
                Phase = AttackExecutionPhase.Telegraph,
            });
            this.bus.Publish(new EnemyAttackPhaseSignal
            {
                MoveId = CombatMoveId.MeleeSlash,
                Phase = AttackExecutionPhase.Active,
            });

            CollectionAssert.AreEqual(new[] { telegraph, impactSlash }, this.audio.Played);
            CollectionAssert.DoesNotContain(this.audio.Played, playerSwingStandIn);
            Object.DestroyImmediate(telegraph);
            Object.DestroyImmediate(impactSlash);
            Object.DestroyImmediate(playerSwingStandIn);
        }

        [Test]
        public void EnemyAttackPhase_RangedShot_TelegraphsWithoutASlashImpact()
        {
            var telegraph = ScriptableObject.CreateInstance<SoundCue>();
            var impactSlash = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "enemyTelegraph", telegraph);
            SetPrivate(this.director, "impactSlash", impactSlash);

            this.bus.Publish(new EnemyAttackPhaseSignal
            {
                MoveId = CombatMoveId.RangedShot,
                Phase = AttackExecutionPhase.Telegraph,
            });
            this.bus.Publish(new EnemyAttackPhaseSignal
            {
                MoveId = CombatMoveId.RangedShot,
                Phase = AttackExecutionPhase.Active,
            });

            CollectionAssert.AreEqual(new[] { telegraph }, this.audio.Played);
            Object.DestroyImmediate(telegraph);
            Object.DestroyImmediate(impactSlash);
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

        [Test]
        public void Healed_FromVitalRegen_DoesNotPlayHealCue()
        {
            var heal = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "heal", heal);

            this.bus.Publish(new HealedSignal
            {
                Source = new FakeVitalRegen(),
                Target = this.playerHealth,
                Amount = 1f / 60f,
            });

            Assert.IsEmpty(this.audio.Played);

            this.bus.Publish(new HealedSignal
            {
                Source = new DiscreteHealSource(),
                Target = this.playerHealth,
                Amount = 10f,
            });

            CollectionAssert.AreEqual(new[] { heal }, this.audio.Played);
            Object.DestroyImmediate(heal);
        }

        [Test]
        public void DoorAndHealAndShopDeny_PlayAssignedCues()
        {
            var open = ScriptableObject.CreateInstance<SoundCue>();
            var close = ScriptableObject.CreateInstance<SoundCue>();
            var heal = ScriptableObject.CreateInstance<SoundCue>();
            var deny = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "doorOpen", open);
            SetPrivate(this.director, "doorClose", close);
            SetPrivate(this.director, "heal", heal);
            SetPrivate(this.director, "shopDeny", deny);

            this.bus.Publish(new DoorOpeningSignal());
            this.bus.Publish(new DoorClosingSignal());
            this.bus.Publish(new HealedSignal { Target = this.playerHealth, Amount = 10f });
            this.bus.Publish(new ShopPurchaseFailedSignal { Index = 0 });

            CollectionAssert.AreEqual(new[] { open, close, heal, deny }, this.audio.Played);
            Object.DestroyImmediate(open);
            Object.DestroyImmediate(close);
            Object.DestroyImmediate(heal);
            Object.DestroyImmediate(deny);
        }

        [Test]
        public void DoorCompletionSignals_DoNotPlayDoorCues()
        {
            var open = ScriptableObject.CreateInstance<SoundCue>();
            var close = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "doorOpen", open);
            SetPrivate(this.director, "doorClose", close);

            this.bus.Publish(new DoorOpenedSignal());
            this.bus.Publish(new DoorClosedSignal());

            Assert.IsEmpty(this.audio.Played);
            Object.DestroyImmediate(open);
            Object.DestroyImmediate(close);
        }

        [Test]
        public void OfferingTaken_BranchesShopPurchase()
        {
            var offering = ScriptableObject.CreateInstance<SoundCue>();
            var shop = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "offeringTaken", offering);
            SetPrivate(this.director, "shopPurchase", shop);

            this.bus.Publish(new BoonGrantedSignal { Source = RunChoiceSource.Offering });
            this.bus.Publish(new BoonGrantedSignal { Source = RunChoiceSource.Shop });

            CollectionAssert.AreEqual(new[] { offering, shop }, this.audio.Played);
            Object.DestroyImmediate(offering);
            Object.DestroyImmediate(shop);
        }

        [Test]
        public void UiPauseChanged_TransitionsAndPlaysScreenCues()
        {
            var open = ScriptableObject.CreateInstance<SoundCue>();
            var close = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "screenOpen", open);
            SetPrivate(this.director, "screenClose", close);

            this.bus.Publish(new UiPauseChangedSignal { IsPaused = true });
            Assert.AreEqual(AudioSnapshotId.Paused, this.audio.LastSnapshot);

            this.bus.Publish(new UiPauseChangedSignal { IsPaused = false });
            Assert.AreEqual(AudioSnapshotId.Gameplay, this.audio.LastSnapshot);
            CollectionAssert.AreEqual(new[] { open, close }, this.audio.Played);
            Object.DestroyImmediate(open);
            Object.DestroyImmediate(close);
        }

        [Test]
        public void InteractAccepted_PlaysAssignedCue()
        {
            var accept = ScriptableObject.CreateInstance<SoundCue>();
            SetPrivate(this.director, "interactAccept", accept);

            this.bus.Publish(new InteractAcceptedSignal());

            CollectionAssert.AreEqual(new[] { accept }, this.audio.Played);
            Object.DestroyImmediate(accept);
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

            public List<float> Volumes { get; } = new();

            public List<SoundCue> Stopped { get; } = new();

            public List<(SoundCue Cue, float Duration)> Crossfades { get; } = new();

            public AudioSnapshotId? LastSnapshot { get; set; }

            public void Play(SoundCue cue) => this.Play(cue, 1f);

            public void Play(SoundCue cue, float volume)
            {
                this.Played.Add(cue);
                this.Volumes.Add(volume);
            }

            public void PlayAt(SoundCue cue, UnityEngine.Vector3 worldPosition) => this.Played.Add(cue);

            public void Stop(SoundCue cue) => this.Stopped.Add(cue);

            public void Crossfade(SoundCue cue, float durationSeconds) =>
                this.Crossfades.Add((cue, durationSeconds));

            public void TransitionTo(AudioSnapshotId snapshot) => this.LastSnapshot = snapshot;

            public void SetBusVolume(AudioBus bus, float linear01)
            {
            }
        }

        private sealed class FakePlayerService : IPlayerService
        {
            public IPlayer Player { get; set; }
        }

        private sealed class FakeVitalRegen : IVitalRegen, IHealingSource
        {
            public float HealthPerSecond { get; private set; }

            public float ManaPerSecond { get; private set; }

            public void AddHealthRegen(float amount) => this.HealthPerSecond += amount;

            public void AddManaRegen(float amount) => this.ManaPerSecond += amount;

            public void CaptureBaseline()
            {
            }

            public void ResetTuning()
            {
                this.HealthPerSecond = 0f;
                this.ManaPerSecond = 0f;
            }
        }

        private sealed class DiscreteHealSource : IHealingSource
        {
        }

        private sealed class FakePlayer : IPlayer
        {
            public FakePlayer(HealthBehaviour health)
            {
                this.Health = health;
            }

            public Transform Root => this.Health.transform;

            public bool IsDefeated => false;

            public HealthBehaviour Health { get; }
        }
    }
}

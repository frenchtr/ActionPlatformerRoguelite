using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Application.Room;
using TravisRFrench.ActionPlatformerRoguelite.Content.Room;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Room;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Room;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using ExperienceModel = TravisRFrench.ActionPlatformerRoguelite.Domain.Experience.Experience;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class RunEndTrackerTests
    {
        [Test]
        public void PlayerKilled_EndsRunAsDeath_AndAwardsCurrency()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var experience = new FakeHasExperience(3);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            var defeatCompletions = 0;
            bus.Subscribe<RunEndedSignal>(ended.Add);
            bus.Subscribe<PlayerDefeatCompletedSignal>(_ => defeatCompletions++);

            using var tracker = new RunEndTracker(player, experience, bus, wallet, startTimeOverride: 0f);

            player.Health.TakeDamage(null, 10f, null);
            // Killable publishes KilledSignal; simulate it directly for unit scope.
            bus.Publish(new KilledSignal { Target = player });

            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Death));
            Assert.That(ended[0].Summary.Level, Is.EqualTo(3));
            Assert.That(ended[0].Summary.CurrencyEarned, Is.EqualTo(2)); // level-1
            Assert.That(wallet.Balance, Is.EqualTo(2));
            Assert.That(defeatCompletions, Is.EqualTo(0));
        }

        [Test]
        public void NonBossKill_IncrementsKills_DoesNotEndRun()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var other = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = 0;
            bus.Subscribe<RunEndedSignal>(_ => ended++);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);

            bus.Publish(new KilledSignal { Target = other });

            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(tracker.Kills, Is.EqualTo(1));
            Assert.That(ended, Is.EqualTo(0));
        }

        [Test]
        public void EndRunVictory_IncludesWinBonusAndBuild()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            RunEndedSignal? ended = null;
            bus.Subscribe<RunEndedSignal>(signal => ended = signal);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(2), bus, wallet, startTimeOverride: 0f);
            bus.Publish(new BoonGrantedSignal { DisplayName = "Iron Skin" });
            bus.Publish(new KilledSignal { Target = new FakeHasHealth(bus, 1f) });

            tracker.EndRun(RunOutcome.Victory);

            Assert.That(ended.HasValue, Is.True);
            Assert.That(ended.Value.Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(ended.Value.Summary.Kills, Is.EqualTo(1));
            Assert.That(ended.Value.Summary.Build.Count, Is.EqualTo(1));
            Assert.That(ended.Value.Summary.Build[0].Title, Is.EqualTo("Iron Skin"));
            Assert.That(ended.Value.Summary.Build[0].Source, Is.EqualTo(RunChoiceSource.Offering));
            Assert.That(ended.Value.Summary.CurrencyEarned, Is.EqualTo(1 + 1 + 25));
        }

        [Test]
        public void PlayerDiedSignal_EndsRunAsDeath()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            RunEndedSignal? ended = null;
            bus.Subscribe<RunEndedSignal>(signal => ended = signal);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            bus.Publish(new DiedSignal { Target = player });

            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.HasValue, Is.True);
            Assert.That(ended.Value.Outcome, Is.EqualTo(RunOutcome.Death));
        }

        [Test]
        public void RoomCleared_DoesNotEndRun()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = 0;
            bus.Subscribe<RunEndedSignal>(_ => ended++);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            bus.Publish(new KilledSignal { Target = new FakeHasHealth(bus, 1f) });
            bus.Publish(new RoomClearedSignal { RoomId = "Horde_01" });

            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(tracker.Kills, Is.EqualTo(1));
            Assert.That(ended, Is.EqualTo(0));
            Assert.That(wallet.Balance, Is.EqualTo(0));
        }

        [Test]
        public void EliteRoomCleared_DoesNotEndRun()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = 0;
            bus.Subscribe<RunEndedSignal>(_ => ended++);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            bus.Publish(new RoomClearedSignal { RoomId = "Elite" });

            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended, Is.EqualTo(0));
        }

        [Test]
        public void EndRun_IsIdempotent()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = 0;
            bus.Subscribe<RunEndedSignal>(_ => ended++);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            tracker.EndRun(RunOutcome.Death);
            tracker.EndRun(RunOutcome.Victory);

            Assert.That(ended, Is.EqualTo(1));
        }

        [Test]
        public void ResetForNewRun_ClearsEndedStateAndAllowsAnotherEnd()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = 0;
            bus.Subscribe<RunEndedSignal>(_ => ended++);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(2), bus, wallet, startTimeOverride: 0f);
            bus.Publish(new BoonGrantedSignal { DisplayName = "Iron Skin" });
            bus.Publish(new KilledSignal { Target = new FakeHasHealth(bus, 1f) });
            tracker.EndRun(RunOutcome.Victory);

            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(tracker.Kills, Is.EqualTo(1));
            Assert.That(ended, Is.EqualTo(1));

            tracker.ResetForNewRun(startTimeOverride: 0f);

            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(tracker.PendingBossVictory, Is.False);
            Assert.That(tracker.Kills, Is.EqualTo(0));
            Assert.That(tracker.Build.Count, Is.EqualTo(0));

            tracker.EndRun(RunOutcome.Victory);
            Assert.That(ended, Is.EqualTo(2));
            Assert.That(tracker.HasEnded, Is.True);
        }

        [Test]
        public void EndRun_PrependsStarterChoices_BeforeSessionClears()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var session = new FakeRunSession("starter_weapon", "starter_ability");
            RunEndedSignal? ended = null;
            bus.Subscribe<RunEndedSignal>(signal => ended = signal);

            using var tracker = new RunEndTracker(
                player,
                new FakeHasExperience(1),
                bus,
                wallet,
                session,
                startTimeOverride: 0f);
            bus.Publish(new BoonGrantedSignal
            {
                DisplayName = "Iron Skin",
                Description = "Tough hide",
                Source = RunChoiceSource.Offering,
            });

            tracker.EndRun(RunOutcome.Death);

            Assert.That(ended.HasValue, Is.True);
            Assert.That(ended.Value.Summary.Build.Count, Is.EqualTo(3));
            Assert.That(ended.Value.Summary.Build[0].Title, Is.EqualTo("starter_weapon"));
            Assert.That(ended.Value.Summary.Build[0].Source, Is.EqualTo(RunChoiceSource.Starter));
            Assert.That(ended.Value.Summary.Build[1].Title, Is.EqualTo("starter_ability"));
            Assert.That(ended.Value.Summary.Build[1].Source, Is.EqualTo(RunChoiceSource.Starter));
            Assert.That(ended.Value.Summary.Build[2].Title, Is.EqualTo("Iron Skin"));
            Assert.That(ended.Value.Summary.Build[2].Description, Is.EqualTo("Tough hide"));
            Assert.That(session.EndRunCalls, Is.EqualTo(1));
            Assert.That(session.WeaponId, Is.EqualTo(string.Empty));
        }

        [Test]
        public void ShopSourcedOfferingTaken_IsTrackedAsShopChoice()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            RunEndedSignal? ended = null;
            bus.Subscribe<RunEndedSignal>(signal => ended = signal);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            bus.Publish(new BoonGrantedSignal
            {
                DisplayName = "Shop Heal",
                Description = "Bought",
                Source = RunChoiceSource.Shop,
            });
            tracker.EndRun(RunOutcome.Death);

            Assert.That(ended.Value.Summary.Build.Count, Is.EqualTo(1));
            Assert.That(ended.Value.Summary.Build[0].Title, Is.EqualTo("Shop Heal"));
            Assert.That(ended.Value.Summary.Build[0].Source, Is.EqualTo(RunChoiceSource.Shop));
        }

        [Test]
        public void OfferingBuildChanged_PublishesTakesInOrder_IncludingShopAndDraft()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var builds = new List<BoonBuildChangedSignal>();
            bus.Subscribe<BoonBuildChangedSignal>(builds.Add);
            var shopIcon = CreateSprite();
            var draftIcon = CreateSprite();

            try
            {
                using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
                bus.Publish(new BoonGrantedSignal
                {
                    Id = "shop-heal",
                    DisplayName = "Shop Heal",
                    Description = "Bought",
                    Icon = shopIcon,
                    Source = RunChoiceSource.Shop,
                });
                bus.Publish(new BoonGrantedSignal
                {
                    Id = "iron-skin",
                    DisplayName = "Iron Skin",
                    Icon = draftIcon,
                    Source = RunChoiceSource.Offering,
                });
                bus.Publish(new BoonGrantedSignal
                {
                    Id = "iron-skin",
                    DisplayName = "Iron Skin",
                    Icon = draftIcon,
                    Source = RunChoiceSource.Offering,
                });
                bus.Publish(new BoonGrantedSignal
                {
                    DisplayName = string.Empty,
                    Icon = shopIcon,
                    Source = RunChoiceSource.Offering,
                });

                Assert.That(tracker.Build.Count, Is.EqualTo(3));
                Assert.That(builds.Count, Is.EqualTo(3));
                Assert.That(builds[2].Build.Count, Is.EqualTo(3));
                Assert.That(builds[2].Build[0].Id, Is.EqualTo("shop-heal"));
                Assert.That(builds[2].Build[0].Title, Is.EqualTo("Shop Heal"));
                Assert.That(builds[2].Build[0].Source, Is.EqualTo(RunChoiceSource.Shop));
                Assert.That(builds[2].Build[0].Icon, Is.SameAs(shopIcon));
                Assert.That(builds[2].Build[1].Id, Is.EqualTo("iron-skin"));
                Assert.That(builds[2].Build[1].Source, Is.EqualTo(RunChoiceSource.Offering));
                Assert.That(builds[2].Build[1].Icon, Is.SameAs(draftIcon));
                Assert.That(builds[2].Build[2].Id, Is.EqualTo("iron-skin"));
                Assert.That(builds[2].Build[2].Icon, Is.SameAs(draftIcon));
            }
            finally
            {
                DestroySprite(shopIcon);
                DestroySprite(draftIcon);
            }
        }

        [Test]
        public void OfferingBuildChanged_ResetForNewRun_PublishesEmptyBuild()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var builds = new List<BoonBuildChangedSignal>();
            bus.Subscribe<BoonBuildChangedSignal>(builds.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            bus.Publish(new BoonGrantedSignal { DisplayName = "Iron Skin" });
            tracker.ResetForNewRun(startTimeOverride: 0f);

            Assert.That(builds.Count, Is.EqualTo(2));
            Assert.That(builds[1].Build, Is.Not.Null);
            Assert.That(builds[1].Build.Count, Is.EqualTo(0));
            Assert.That(tracker.Build.Count, Is.EqualTo(0));
        }

        [Test]
        public void OfferingBuildChanged_EndRun_DoesNotPublishStarterRows()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var session = new FakeRunSession("starter_weapon", "starter_ability");
            var builds = new List<BoonBuildChangedSignal>();
            RunEndedSignal? ended = null;
            bus.Subscribe<BoonBuildChangedSignal>(builds.Add);
            bus.Subscribe<RunEndedSignal>(signal => ended = signal);

            using var tracker = new RunEndTracker(
                player,
                new FakeHasExperience(1),
                bus,
                wallet,
                session,
                startTimeOverride: 0f);
            bus.Publish(new BoonGrantedSignal
            {
                DisplayName = "Iron Skin",
                Source = RunChoiceSource.Offering,
            });

            tracker.EndRun(RunOutcome.Death);

            Assert.That(builds.Count, Is.EqualTo(1));
            Assert.That(builds[0].Build.Count, Is.EqualTo(1));
            Assert.That(builds[0].Build[0].Source, Is.EqualTo(RunChoiceSource.Offering));
            Assert.That(ended.Value.Summary.Build.Count, Is.EqualTo(3));
            Assert.That(ended.Value.Summary.Build[0].Source, Is.EqualTo(RunChoiceSource.Starter));
        }

        [TestCase(RunOutcome.Death)]
        [TestCase(RunOutcome.Victory)]
        public void EndRun_ResetsPlayerExperience_AndKeepsPreResetLevelInSummary(RunOutcome outcome)
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var experience = new FakeHasExperience(4);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            RunEndedSignal? ended = null;
            bus.Subscribe<RunEndedSignal>(signal => ended = signal);

            using var tracker = new RunEndTracker(player, experience, bus, wallet, startTimeOverride: 0f);
            tracker.EndRun(outcome);

            var fake = (FakeExperience)experience.Experience;
            Assert.That(fake.ResetCalls, Is.EqualTo(1));
            Assert.That(ended.HasValue, Is.True);
            Assert.That(ended.Value.Summary.Level, Is.EqualTo(4));
        }

        [Test]
        public void EndRun_CalledTwice_ResetsExperienceOnce()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var experience = new FakeHasExperience(2);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();

            using var tracker = new RunEndTracker(player, experience, bus, wallet, startTimeOverride: 0f);
            tracker.EndRun(RunOutcome.Death);
            tracker.EndRun(RunOutcome.Victory);

            Assert.That(((FakeExperience)experience.Experience).ResetCalls, Is.EqualTo(1));
        }

        [Test]
        public void EndRun_WithRealExperience_ResetsLevelAndCurrentButSummaryKeepsLevel()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var entity = new RealExperienceHolder();
            using var experience = new ExperienceModel(entity, bus, baseRequired: 100f);
            entity.Experience = experience;
            experience.Gain(null, 250f);
            RunEndedSignal? ended = null;
            bus.Subscribe<RunEndedSignal>(signal => ended = signal);

            Assert.That(experience.Level, Is.EqualTo(2));

            using var tracker = new RunEndTracker(player, entity, bus, wallet, startTimeOverride: 0f);
            tracker.EndRun(RunOutcome.Death);

            Assert.That(ended.Value.Summary.Level, Is.EqualTo(2));
            Assert.That(experience.Level, Is.EqualTo(1));
            Assert.That(experience.Current.Value, Is.EqualTo(0f));
        }

        [Test]
        public void TryRemoveLatestChoice_DropsNewestNonStarter_AndPublishes()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var builds = new List<BoonBuildChangedSignal>();
            bus.Subscribe<BoonBuildChangedSignal>(builds.Add);

            using var tracker = new RunEndTracker(
                player,
                new FakeHasExperience(1),
                bus,
                wallet: null,
                startTimeOverride: 0f);
            bus.Publish(new BoonGrantedSignal
            {
                Id = "sword",
                DisplayName = "Sword",
                Source = RunChoiceSource.Starter,
            });
            bus.Publish(new BoonGrantedSignal
            {
                Id = "IronSkin",
                DisplayName = "Iron Skin",
                Source = RunChoiceSource.Offering,
            });
            bus.Publish(new BoonGrantedSignal
            {
                Id = "ironskin",
                DisplayName = "Iron Skin Again",
                Source = RunChoiceSource.Offering,
            });
            builds.Clear();

            Assert.That(tracker.TryRemoveLatestChoice("IRONSKIN"), Is.True);
            Assert.That(tracker.Build.Count, Is.EqualTo(2));
            Assert.That(tracker.Build[1].Title, Is.EqualTo("Iron Skin"));
            Assert.That(builds.Count, Is.EqualTo(1));
            Assert.That(builds[0].Build.Count, Is.EqualTo(2));

            Assert.That(tracker.TryRemoveLatestChoice("ironskin"), Is.True);
            Assert.That(tracker.Build.Count, Is.EqualTo(1));
            Assert.That(tracker.Build[0].Source, Is.EqualTo(RunChoiceSource.Starter));
            Assert.That(tracker.TryRemoveLatestChoice("sword"), Is.False);
            Assert.That(tracker.Build.Count, Is.EqualTo(1));
            Assert.That(tracker.TryRemoveLatestChoice("missing"), Is.False);
        }

        private static Sprite CreateSprite()
        {
            var texture = new Texture2D(2, 2);
            return Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
        }

        private static void DestroySprite(Sprite sprite)
        {
            if (sprite == null)
            {
                return;
            }

            var texture = sprite.texture;
            Object.DestroyImmediate(sprite);
            if (texture != null)
            {
                Object.DestroyImmediate(texture);
            }
        }

        private sealed class RealExperienceHolder : IHasExperience
        {
            public IExperience Experience { get; set; }
        }

        private sealed class FakeRunSession : IRunSession
        {
            public FakeRunSession(string weaponId, string abilityId)
            {
                this.WeaponId = weaponId;
                this.AbilityId = abilityId;
                this.IsActive = true;
            }

            public bool IsActive { get; private set; }
            public string WeaponId { get; private set; }
            public string AbilityId { get; private set; }
            public int EndRunCalls { get; private set; }

            public void BeginRun(StarterKitDefinition kit)
            {
            }

            public void SetAbilityId(string abilityId)
            {
                this.AbilityId = abilityId ?? string.Empty;
            }

            public void EndRun()
            {
                this.EndRunCalls++;
                this.IsActive = false;
                this.WeaponId = string.Empty;
                this.AbilityId = string.Empty;
            }
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public FakeHasHealth(ISignalBus bus, float maximum)
            {
                this.Health = new global::TravisRFrench.ActionPlatformerRoguelite.Domain.Health.Health(this, bus, maximum);
                this.Health.Reset();
            }

            public IHealth Health { get; }
        }

        private sealed class FakeHasExperience : IHasExperience
        {
            public FakeHasExperience(int level)
            {
                this.Experience = new FakeExperience(level);
            }

            public IExperience Experience { get; }
        }

        private sealed class FakeExperience : IExperience
        {
            public FakeExperience(int level)
            {
                this.Level = level;
            }

            public int Level { get; }
            public int ResetCalls { get; private set; }
            public IStat Current { get; } = new FakeStat(0f);
            public IStat Required { get; } = new FakeStat(100f);

            public void Gain(IExperienceSource source, float amount)
            {
            }

            public void Reset()
            {
                this.ResetCalls++;
            }
        }

        private sealed class FakeStat : IStat
        {
            public FakeStat(float value)
            {
                this.Value = value;
            }

            public float Base { get; set; }
            public float Value { get; }
            public IReadOnlyList<StatModifier> Modifiers { get; } = System.Array.Empty<StatModifier>();
            public event System.Action Changed
            {
                add { }
                remove { }
            }

            public void AddModifier(StatModifier modifier)
            {
            }

            public bool RemoveModifier(StatModifier modifier) => false;

            public int RemoveModifiersFromSource(object source) => 0;

            public void ClearModifiers()
            {
            }

            public void Recalculate()
            {
            }
        }
    }
}

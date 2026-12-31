using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class BossClearFlowTests
    {
        private const int VictoryCurrency = 26;
        private const int DeathCurrencyWithBossKill = 1;

        [Test]
        public void BossRoomCleared_BanksMetaCurrency_WithoutAnOffering()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            bus.Publish(new BoonGrantedSignal { DisplayName = "Iron Skin", Source = RunChoiceSource.Offering });
            using var flow = new BossClearFlow(bus, tracker);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(flow.IsWaitingForCelebration, Is.False);
            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(tracker.PendingBossVictory, Is.False);
            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(ended[0].Summary.CurrencyEarned, Is.EqualTo(VictoryCurrency));
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));
            Assert.That(ended[0].Summary.Build.Count, Is.EqualTo(1));
            Assert.That(ended[0].Summary.Build[0].Title, Is.EqualTo("Iron Skin"));

            bus.Publish(new BoonGrantedSignal { DisplayName = "Boss Gift", Source = RunChoiceSource.Offering });

            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));
            Assert.That(ended[0].Summary.Build.Count, Is.EqualTo(1));
        }

        [Test]
        public void OtherRoomCleared_DoesNotBankOrEnd()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(bus, tracker, roomId: "Boss_A");

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(flow.IsWaitingForCelebration, Is.False);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(0));

            bus.Publish(new RoomClearedSignal { RoomId = "Boss_A" });

            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));
        }

        [Test]
        public void RunEnded_ResetsWaitingState_SoNextBossClearBanksAgain()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(bus, tracker);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));

            tracker.ResetForNewRun(startTimeOverride: 10f);
            bus.Publish(new BoonGrantedSignal { DisplayName = "Next Run Offering", Source = RunChoiceSource.Offering });

            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(2));
            Assert.That(ended[1].Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(ended[1].Summary.CurrencyEarned, Is.EqualTo(VictoryCurrency));
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency * 2));
            Assert.That(flow.IsWaitingForFanfare, Is.False);
        }

        [Test]
        public void SecondRun_ShopPurchaseDoesNotEndRun_AndBossClearBanksAgain()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(bus, tracker);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));

            tracker.ResetForNewRun(startTimeOverride: 20f);
            bus.Publish(new BoonGrantedSignal { DisplayName = "Shop Relic", Source = RunChoiceSource.Shop });

            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(1));

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(2));
            Assert.That(ended[1].Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency * 2));
            Assert.That(flow.IsWaitingForCelebration, Is.False);
        }

        [Test]
        public void BossRoomCleared_WithCelebration_BanksOnlyAfterTheBeat()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(bus, tracker, waitForDeathCelebration: true);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(flow.IsWaitingForCelebration, Is.True);
            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(tracker.PendingBossVictory, Is.True);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(0));
            Assert.That(ended.Count, Is.EqualTo(0));

            bus.Publish(new BoonGrantedSignal { DisplayName = "Boss Gift", Source = RunChoiceSource.Offering });

            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(0));

            bus.Publish(new BossDeathCelebratedSignal());

            Assert.That(flow.IsWaitingForCelebration, Is.False);
            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(ended[0].Summary.CurrencyEarned, Is.EqualTo(VictoryCurrency));
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));
        }

        [Test]
        public void DeathDuringCelebration_BanksDeathCurrency_NotTheWinBonus()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(bus, tracker, waitForDeathCelebration: true);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            Assert.That(flow.IsWaitingForCelebration, Is.True);

            tracker.EndRun(RunOutcome.Death);

            Assert.That(flow.IsWaitingForCelebration, Is.False);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Death));
            Assert.That(ended[0].Summary.CurrencyEarned, Is.EqualTo(DeathCurrencyWithBossKill));
            Assert.That(wallet.Balance, Is.EqualTo(DeathCurrencyWithBossKill));

            bus.Publish(new BossDeathCelebratedSignal());
            bus.Publish(new BoonGrantedSignal { DisplayName = "Late Gift", Source = RunChoiceSource.Offering });

            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Death));
            Assert.That(wallet.Balance, Is.EqualTo(DeathCurrencyWithBossKill));
        }

        [Test]
        public void BossRoomCleared_WithFanfare_BanksOnlyAfterFanfare()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(
                bus,
                tracker,
                waitForDeathCelebration: true,
                waitForVictoryFanfare: true);
            var requests = 0;
            bus.Subscribe<BossVictoryFanfareRequestedSignal>(signal =>
            {
                requests++;
                signal.Request.Accept();
            });

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(flow.IsWaitingForCelebration, Is.True);
            Assert.That(requests, Is.EqualTo(0));
            Assert.That(wallet.Balance, Is.EqualTo(0));

            bus.Publish(new BossDeathCelebratedSignal());

            Assert.That(requests, Is.EqualTo(1));
            Assert.That(flow.IsWaitingForCelebration, Is.False);
            Assert.That(flow.IsWaitingForFanfare, Is.True);
            Assert.That(tracker.PendingBossVictory, Is.True);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(0));

            bus.Publish(new BoonGrantedSignal { DisplayName = "Boss Gift", Source = RunChoiceSource.Offering });

            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(0));

            bus.Publish(new BossVictoryFanfareFinishedSignal());

            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(ended[0].Summary.CurrencyEarned, Is.EqualTo(VictoryCurrency));
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));
        }

        [Test]
        public void BossRoomCleared_WithFanfare_NoAcceptorBanksImmediately()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(
                bus,
                tracker,
                waitForDeathCelebration: true,
                waitForVictoryFanfare: true);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            bus.Publish(new BossDeathCelebratedSignal());

            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));
        }

        [Test]
        public void BossRoomCleared_WithFanfare_SyncFinishBanksOnce()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(
                bus,
                tracker,
                waitForDeathCelebration: true,
                waitForVictoryFanfare: true);
            bus.Subscribe<BossVictoryFanfareRequestedSignal>(signal =>
            {
                signal.Request.Accept();
                bus.Publish(new BossVictoryFanfareFinishedSignal());
            });

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            bus.Publish(new BossDeathCelebratedSignal());

            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));
        }

        [Test]
        public void DeathDuringFanfare_DoesNotBankTheWinBonus()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(
                bus,
                tracker,
                waitForDeathCelebration: true,
                waitForVictoryFanfare: true);
            bus.Subscribe<BossVictoryFanfareRequestedSignal>(signal => signal.Request.Accept());

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            bus.Publish(new BossDeathCelebratedSignal());
            Assert.That(flow.IsWaitingForFanfare, Is.True);

            tracker.EndRun(RunOutcome.Death);

            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Death));
            Assert.That(wallet.Balance, Is.EqualTo(DeathCurrencyWithBossKill));

            bus.Publish(new BossVictoryFanfareFinishedSignal());
            bus.Publish(new BoonGrantedSignal { DisplayName = "Late Gift", Source = RunChoiceSource.Offering });

            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Death));
            Assert.That(wallet.Balance, Is.EqualTo(DeathCurrencyWithBossKill));
        }

        [Test]
        public void RunEndTracker_IgnoresBossKill_WithoutNotify()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = 0;
            bus.Subscribe<RunEndedSignal>(_ => ended++);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);

            var bossGo = new GameObject("Boss");
            bossGo.AddComponent<BossMarker>();
            var bossHealth = FakeHasHealthComponent.Create(bus, 1f, bossGo);

            bus.Publish(new KilledSignal { Target = bossHealth });

            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(tracker.Kills, Is.EqualTo(0));
            Assert.That(ended, Is.EqualTo(0));
            Assert.That(wallet.Balance, Is.EqualTo(0));

            Object.DestroyImmediate(bossGo);
        }

        [Test]
        public void ScriptedBoss_BanksAndOpensSummary_WithoutAnOffering()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);
            var offered = 0;
            RunSummaryData? shown = null;

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(
                bus,
                tracker,
                pushBossOffering: () =>
                {
                    offered++;
                    return true;
                },
                pushScriptedSummary: summary =>
                {
                    shown = summary;
                    return true;
                });

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(offered, Is.EqualTo(0));
            Assert.That(flow.IsWaitingForEndlessChoice, Is.True);
            Assert.That(flow.IsWaitingForOffering, Is.False);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(tracker.PendingBossVictory, Is.True);
            Assert.That(shown.HasValue, Is.True);
            Assert.That(shown.Value.Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(shown.Value.CurrencyEarned, Is.EqualTo(VictoryCurrency));
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));
            Assert.That(ended, Is.Empty);
        }

        [Test]
        public void Continue_DoesNotEndTheRun_AndClearsPendingVictory()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);
            var continued = 0;

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(
                bus,
                tracker,
                pushScriptedSummary: _ => true,
                onEndlessContinued: () => continued++);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            bus.Publish(new EndlessContinueChoiceSignal(continueRun: true));

            Assert.That(continued, Is.EqualTo(1));
            Assert.That(flow.IsEndless, Is.True);
            Assert.That(flow.IsWaitingForEndlessChoice, Is.False);
            Assert.That(tracker.PendingBossVictory, Is.False);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));
            Assert.That(ended, Is.Empty);

            tracker.EndRun(RunOutcome.Death);

            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Death));
            Assert.That(ended[0].Summary.CurrencyEarned, Is.EqualTo(0));
        }

        [Test]
        public void Decline_StillCompletesBossVictory()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);
            var continued = 0;

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(
                bus,
                tracker,
                pushScriptedSummary: _ => true,
                onEndlessContinued: () => continued++);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            bus.Publish(new EndlessContinueChoiceSignal(continueRun: false));

            Assert.That(continued, Is.EqualTo(0));
            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(ended[0].Summary.CurrencyEarned, Is.EqualTo(VictoryCurrency));
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));
        }

        [Test]
        public void LaterBoss_Offers_AndDoesNotOpenTheSummary()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);
            var offered = 0;
            var summaries = 0;
            var continued = 0;

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(
                bus,
                tracker,
                pushBossOffering: () =>
                {
                    offered++;
                    return true;
                },
                pushScriptedSummary: _ =>
                {
                    summaries++;
                    return true;
                },
                onEndlessContinued: () => continued++);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            bus.Publish(new EndlessContinueChoiceSignal(continueRun: true));

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(summaries, Is.EqualTo(1));
            Assert.That(offered, Is.EqualTo(1));
            Assert.That(flow.IsWaitingForOffering, Is.True);
            Assert.That(flow.IsWaitingForEndlessChoice, Is.False);
            Assert.That(tracker.HasEnded, Is.False);

            bus.Publish(new OfferingResolvedSignal { GrantedBoon = true });

            Assert.That(continued, Is.EqualTo(2));
            Assert.That(summaries, Is.EqualTo(1));
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(tracker.PendingBossVictory, Is.False);
            Assert.That(ended, Is.Empty);
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));
        }

        [Test]
        public void SummaryUnavailable_EndsTheRun()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(
                bus,
                tracker,
                pushBossOffering: () => true,
                pushScriptedSummary: _ => false);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(flow.IsWaitingForEndlessChoice, Is.False);
            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(ended[0].Summary.CurrencyEarned, Is.EqualTo(VictoryCurrency));
            Assert.That(wallet.Balance, Is.EqualTo(VictoryCurrency));
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public FakeHasHealth(ISignalBus bus, float maximum)
            {
                this.Health = new global::TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health(this, bus, maximum);
                this.Health.Reset();
            }

            public IHealth Health { get; }
        }

        private sealed class FakeHasHealthComponent : MonoBehaviour, IHasHealth
        {
            public IHealth Health { get; private set; }

            public static FakeHasHealthComponent Create(ISignalBus bus, float maximum, GameObject host)
            {
                var behaviour = host.AddComponent<FakeHasHealthComponent>();
                behaviour.Health = new global::TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health(
                    behaviour, bus, maximum);
                behaviour.Health.Reset();
                return behaviour;
            }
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
            public FakeExperience(int level) => this.Level = level;

            public int Level { get; }
            public IStat Current { get; } = new FakeStat(0f);
            public IStat Required { get; } = new FakeStat(100f);

            public void Gain(IExperienceSource source, float amount)
            {
            }

            public void Reset()
            {
            }
        }

        private sealed class FakeStat : IStat
        {
            public FakeStat(float value) => this.Value = value;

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

using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Tracks in-run stats and publishes <see cref="RunEndedSignal"/> on death,
    /// room wave clear, or boss clear (after boss reward draft).
    /// Separate from the ScriptableObject <see cref="RunSession"/> that holds starter-kit state.
    /// </summary>
    public sealed class RunEndTracker : IDisposable
    {
        private readonly IHasHealth player;
        private readonly IHasExperience playerExperience;
        private readonly ISignalBus signalBus;
        private readonly MetaCurrencyWallet wallet;
        private readonly IRunSession runSession;
        private readonly List<string> build = new();
        private readonly float startTime;
        private bool wasDisposed;
        private bool hasEnded;
        private bool pendingBossVictory;
        private int kills;

        public bool HasEnded => this.hasEnded;
        public bool PendingBossVictory => this.pendingBossVictory;
        public int Kills => this.kills;
        public IReadOnlyList<string> Build => this.build;

        public RunEndTracker(
            IHasHealth player,
            IHasExperience playerExperience,
            ISignalBus signalBus,
            MetaCurrencyWallet wallet,
            IRunSession runSession = null,
            float? startTimeOverride = null)
        {
            this.player = player ?? throw new ArgumentNullException(nameof(player));
            this.playerExperience = playerExperience;
            this.signalBus = signalBus;
            this.wallet = wallet;
            this.runSession = runSession;
            this.startTime = startTimeOverride ?? Time.time;

            this.signalBus?.Subscribe<KilledSignal>(this.OnKilled);
            this.signalBus?.Subscribe<DiedSignal>(this.OnDied);
            this.signalBus?.Subscribe<OfferingTakenSignal>(this.OnOfferingTaken);
            this.signalBus?.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
        }

        public void EndRun(RunOutcome outcome)
        {
            if (this.hasEnded)
            {
                return;
            }

            this.hasEnded = true;

            var level = this.playerExperience?.Experience?.Level ?? 1;
            var duration = Mathf.Max(0f, Time.time - this.startTime);
            var currency = CalculateCurrency(outcome, level, this.kills);
            this.wallet?.Add(currency);
            this.runSession?.EndRun();

            var summary = new RunSummaryData
            {
                Outcome = outcome,
                DurationSeconds = duration,
                Level = level,
                Kills = this.kills,
                Build = this.build.ToArray(),
                CurrencyEarned = currency,
            };

            Debug.Log(
                $"[RunEndTracker] EndRun outcome={outcome} kills={this.kills} level={level} currency={currency}");

            this.signalBus?.Publish(new RunEndedSignal
            {
                Outcome = outcome,
                Summary = summary,
            });
        }

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.signalBus?.Unsubscribe<KilledSignal>(this.OnKilled);
            this.signalBus?.Unsubscribe<DiedSignal>(this.OnDied);
            this.signalBus?.Unsubscribe<OfferingTakenSignal>(this.OnOfferingTaken);
            this.signalBus?.Unsubscribe<RoomClearedSignal>(this.OnRoomCleared);
        }

        private void OnKilled(KilledSignal signal)
        {
            if (this.hasEnded || signal.Target == null)
            {
                return;
            }

            if (ReferenceEquals(signal.Target, this.player))
            {
                this.EndRun(RunOutcome.Death);
                return;
            }

            // Boss clear is owned by BossClearFlow (reward draft, then Victory).
            if (signal.Target is Component component && component.GetComponent<BossMarker>() != null)
            {
                return;
            }

            this.kills++;
        }

        private void OnDied(DiedSignal signal)
        {
            // Kill planes / enemies publish DiedSignal from Health; treat player death as run failure
            // even when Killable/KilledSignal is missing from the target.
            if (this.hasEnded || signal.Target == null)
            {
                return;
            }

            if (ReferenceEquals(signal.Target, this.player))
            {
                this.EndRun(RunOutcome.Death);
            }
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            if (this.hasEnded)
            {
                return;
            }

            // Elite clear is owned by EliteClearFlow (higher-value draft); the run continues.
            if (IsEliteRoomClear(signal.RoomId))
            {
                return;
            }

            // FirstArena is an enemy-clear room; clearing waves ends the run until the chain exists.
            this.EndRun(RunOutcome.Victory);
        }

        private static bool IsEliteRoomClear(string roomId)
        {
            if (string.IsNullOrEmpty(roomId))
            {
                return false;
            }

            return string.Equals(roomId, "Elite", StringComparison.Ordinal)
                || string.Equals(roomId, "EliteArena", StringComparison.Ordinal)
                || string.Equals(roomId, "EliteStub", StringComparison.Ordinal);
        }

        /// <summary>
        /// Marks the boss as cleared and counts the kill without ending the run yet.
        /// </summary>
        public void NotifyBossCleared()
        {
            if (this.hasEnded || this.pendingBossVictory)
            {
                return;
            }

            this.pendingBossVictory = true;
            this.kills++;
        }

        /// <summary>
        /// Ends the run as Victory after the boss reward draft completes.
        /// </summary>
        public void CompleteBossVictory()
        {
            if (this.hasEnded)
            {
                return;
            }

            this.pendingBossVictory = false;
            this.EndRun(RunOutcome.Victory);
        }

        private void OnOfferingTaken(OfferingTakenSignal signal)
        {
            if (this.hasEnded || string.IsNullOrEmpty(signal.DisplayName))
            {
                return;
            }

            this.build.Add(signal.DisplayName);
        }

        private static int CalculateCurrency(RunOutcome outcome, int level, int killCount)
        {
            var amount = killCount + Mathf.Max(0, level - 1);
            if (outcome == RunOutcome.Victory)
            {
                amount += 25;
            }

            return Mathf.Max(0, amount);
        }
    }
}

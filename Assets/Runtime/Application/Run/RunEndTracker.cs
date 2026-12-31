using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Run
{
    /// <summary>
    /// Tracks in-run stats and publishes <see cref="RunEndedSignal"/> on death
    /// or boss clear. Boss victory banks meta currency. Mid-run room clears (including elite)
    /// do not end the run.
    /// Separate from the ScriptableObject <see cref="RunSession"/> that holds starter-kit state.
    /// </summary>
    public sealed class RunEndTracker : IDisposable
    {
        private readonly IHasHealth player;
        private readonly IHasExperience playerExperience;
        private readonly ISignalBus signalBus;
        private readonly MetaCurrencyWallet wallet;
        private readonly IRunSession runSession;
        private readonly List<RunChoiceSummary> build = new();
        private float startTime;
        private bool wasDisposed;
        private bool hasEnded;
        private bool pendingBossVictory;
        private bool scriptedBossPursePaid;
        private int scriptedBossPurseKills;
        private int scriptedBossPurseLevel;
        private int scriptedBossPurseAmount;
        private RunSummaryData scriptedBossSummary;
        private int kills;

        public bool HasEnded => this.hasEnded;
        public bool PendingBossVictory => this.pendingBossVictory;
        public int Kills => this.kills;
        public IReadOnlyList<RunChoiceSummary> Build => this.build;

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
            this.signalBus?.Subscribe<BoonGrantedSignal>(this.OnBoonGranted);
            // Mid-run RoomClearedSignal advances the encounter chain; it must not end the run.
            // Victory comes from boss clear (BossMarker kill or BossClearFlow).
        }

        public void EndRun(RunOutcome outcome)
        {
            if (this.hasEnded)
            {
                return;
            }

            this.hasEnded = true;

            var level = this.playerExperience?.Experience?.Level ?? 1;
            var fresh = CalculateCurrency(outcome, level, this.kills);
            int currency;
            int payable;
            if (this.scriptedBossPursePaid && outcome == RunOutcome.Victory)
            {
                currency = this.scriptedBossPurseAmount;
                payable = 0;
            }
            else if (this.scriptedBossPursePaid)
            {
                var covered = CalculateCurrency(
                    RunOutcome.Death,
                    this.scriptedBossPurseLevel,
                    this.scriptedBossPurseKills);
                currency = Mathf.Max(0, fresh - covered);
                payable = currency;
            }
            else
            {
                currency = fresh;
                payable = fresh;
            }

            if (payable > 0)
            {
                this.wallet?.Add(payable);
            }

            // Capture starter kit before EndRun clears session state.
            // Starter rows are summary-only and must not publish BoonBuildChangedSignal.
            this.PrependStarterChoices();
            this.runSession?.EndRun();

            var summary = this.BuildSummary(outcome, level, currency, includeStarters: false);

            Debug.Log(
                $"[RunEndTracker] EndRun outcome={outcome} kills={this.kills} level={level} currency={currency}");

            // Level is already captured in the summary; XP must not carry into the Hub or next run.
            this.playerExperience?.Experience?.Reset();

            this.signalBus?.Publish(new RunEndedSignal
            {
                Outcome = outcome,
                Summary = summary,
            });
        }

        /// <summary>
        /// Clears ended state so another loop can start from the same tracker instance
        /// (endless Hub → run → Hub).
        /// </summary>
        public void ResetForNewRun(float? startTimeOverride = null)
        {
            this.hasEnded = false;
            this.pendingBossVictory = false;
            this.scriptedBossPursePaid = false;
            this.scriptedBossPurseKills = 0;
            this.scriptedBossPurseLevel = 0;
            this.scriptedBossPurseAmount = 0;
            this.scriptedBossSummary = default;
            this.kills = 0;
            this.build.Clear();
            this.startTime = startTimeOverride ?? Time.time;
            this.PublishBuildChanged();
        }

        /// <summary>
        /// Drops in-run experience without ending the run, paying meta currency,
        /// or publishing <see cref="RunEndedSignal"/>.
        /// </summary>
        public void ClearExperienceForAbandon()
        {
            this.playerExperience?.Experience?.Reset();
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
            this.signalBus?.Unsubscribe<BoonGrantedSignal>(this.OnBoonGranted);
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

            // Boss clear is owned by BossClearFlow (celebration and fanfare, then Victory).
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
        /// Drops the pending victory flag without ending the run. The kill counted by
        /// <see cref="NotifyBossCleared"/> stays.
        /// </summary>
        public void CancelPendingBossVictory()
        {
            this.pendingBossVictory = false;
        }

        /// <summary>
        /// Banks the scripted-boss victory purse and builds the summary without
        /// ending the run. A later <see cref="CompleteBossVictory"/> does not pay it again.
        /// </summary>
        public bool TryPresentScriptedBossClear(out RunSummaryData summary)
        {
            summary = default;
            if (this.hasEnded)
            {
                return false;
            }

            if (!this.scriptedBossPursePaid)
            {
                var level = this.playerExperience?.Experience?.Level ?? 1;
                this.scriptedBossPurseLevel = level;
                this.scriptedBossPurseKills = this.kills;
                this.scriptedBossPurseAmount = CalculateCurrency(RunOutcome.Victory, level, this.kills);
                this.wallet?.Add(this.scriptedBossPurseAmount);
                this.scriptedBossPursePaid = true;
                this.scriptedBossSummary = this.BuildSummary(
                    RunOutcome.Victory,
                    level,
                    this.scriptedBossPurseAmount,
                    includeStarters: true);
            }

            summary = this.scriptedBossSummary;
            return true;
        }

        /// <summary>
        /// Ends the run as Victory. <see cref="EndRun"/> banks any meta currency
        /// that the scripted-boss summary has not already paid.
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

        /// <summary>
        /// Drops the newest non-starter row with this id and publishes the updated build.
        /// </summary>
        public bool TryRemoveLatestChoice(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }

            for (var i = this.build.Count - 1; i >= 0; i--)
            {
                var row = this.build[i];
                if (row.Source == RunChoiceSource.Starter)
                {
                    continue;
                }

                if (!string.Equals(row.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                this.build.RemoveAt(i);
                this.PublishBuildChanged();
                return true;
            }

            return false;
        }

        private void OnBoonGranted(BoonGrantedSignal signal)
        {
            if (this.hasEnded || string.IsNullOrEmpty(signal.DisplayName))
            {
                return;
            }

            this.build.Add(new RunChoiceSummary
            {
                Id = signal.Id,
                Title = signal.DisplayName,
                Description = signal.Description ?? string.Empty,
                Icon = signal.Icon,
                Source = signal.Source,
                ShowRarity = signal.ShowRarity,
                Rarity = signal.Rarity,
                RankCap = signal.RankCap,
            });
            this.PublishBuildChanged();
        }

        private void PublishBuildChanged()
        {
            this.signalBus?.Publish(new BoonBuildChangedSignal
            {
                Build = this.build.ToArray(),
            });
        }

        private RunSummaryData BuildSummary(RunOutcome outcome, int level, int currency, bool includeStarters)
        {
            var rows = new List<RunChoiceSummary>();
            if (includeStarters)
            {
                this.AppendStarterChoices(rows);
            }

            rows.AddRange(this.build);
            return new RunSummaryData
            {
                Outcome = outcome,
                DurationSeconds = Mathf.Max(0f, Time.time - this.startTime),
                Level = level,
                Kills = this.kills,
                Build = rows.ToArray(),
                CurrencyEarned = currency,
            };
        }

        private void PrependStarterChoices()
        {
            var starters = new List<RunChoiceSummary>(2);
            this.AppendStarterChoices(starters);
            if (starters.Count == 0)
            {
                return;
            }

            this.build.InsertRange(0, starters);
        }

        private void AppendStarterChoices(List<RunChoiceSummary> destination)
        {
            if (this.runSession == null)
            {
                return;
            }

            var starters = destination;
            if (!string.IsNullOrEmpty(this.runSession.WeaponId))
            {
                starters.Add(new RunChoiceSummary
                {
                    Id = this.runSession.WeaponId,
                    Title = this.runSession.WeaponId,
                    Description = string.Empty,
                    Icon = null,
                    Source = RunChoiceSource.Starter,
                });
            }

            if (!string.IsNullOrEmpty(this.runSession.AbilityId))
            {
                starters.Add(new RunChoiceSummary
                {
                    Id = this.runSession.AbilityId,
                    Title = this.runSession.AbilityId,
                    Description = string.Empty,
                    Icon = null,
                    Source = RunChoiceSource.Starter,
                });
            }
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

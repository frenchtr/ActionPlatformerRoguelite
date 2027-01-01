using System;
using System.Collections;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Shared arming, death filter, and one-shot clear publish for encounter hosts.
    /// Plain class — scenes keep their existing director behaviours.
    /// </summary>
    public sealed class EncounterSession
    {
        private readonly IEncounterScript script;
        private readonly EncounterClearTracker tracker;
        private IRoomArmingView view;
        private ISignalBus bus;
        private ISignalBus subscribedBus;
        private bool deathSubscribed;
        private bool enterListening;
        private bool hasWaveProgress;
        private WaveProgress lastWaveProgress;
        private System.Func<string> roomIdSource;

        public EncounterSession(IEncounterScript script, EncounterClearTracker tracker = null)
        {
            this.script = script ?? throw new ArgumentNullException(nameof(script));
            this.tracker = tracker ?? new EncounterClearTracker();
        }

        public EncounterSessionPhase Phase { get; private set; } = EncounterSessionPhase.Dormant;

        public EncounterClearTracker Tracker => this.tracker;

        /// <summary>True once armed, including after the fight clears. Means "not dormant".</summary>
        public bool HasBegun => this.Phase != EncounterSessionPhase.Dormant;

        public bool IsDormant => this.Phase == EncounterSessionPhase.Dormant;

        /// <summary>
        /// Who clears this encounter. The outcome module turns it into the clear facts:
        /// flat Gold purse, fanfare suppression, exit hold, and offering beat.
        /// </summary>
        public RoomClearKind ClearKind { get; set; } = RoomClearKind.CombatRoom;

        /// <summary>
        /// The clear outcome facts for <see cref="ClearKind"/>, decided by
        /// <see cref="RoomClearOutcomes"/>.
        /// </summary>
        public RoomClearOutcome ClearOutcome => RoomClearOutcomes.For(this.ClearKind);

        public event Action ClearedPublished;

        public void Configure(ISignalBus signalBus, string nextRoomId)
        {
            this.bus = signalBus;
            this.tracker.Configure(signalBus, nextRoomId);
        }

        public void SetRoomId(string nextRoomId)
        {
            this.tracker.SetRoomId(nextRoomId);
        }

        /// <summary>
        /// Publish reads this at send time so <see cref="RoomClearedSignal.RoomId"/> is the shell id.
        /// </summary>
        public void SetRoomIdSource(System.Func<string> source)
        {
            this.roomIdSource = source;
        }

        /// <summary>
        /// Binds the shell view. When the policy says to arm if the room is missing, arms now.
        /// </summary>
        public void Bind(EncounterArmingPolicy policy, IRoomArmingView roomView, ISignalBus signalBus, string nextRoomId)
        {
            this.AttachView(roomView);
            this.Configure(signalBus, nextRoomId);
            if (policy.ArmWhenRoomMissing && roomView == null)
            {
                this.Arm();
            }
        }

        public void OnHostEnabled(EncounterArmingPolicy policy, IRoomArmingView roomView)
        {
            this.AttachView(roomView);
            this.SubscribeDeath();

            if (policy.StartOnEnable)
            {
                if (policy.UnlockOnImmediateStart)
                {
                    this.view?.UnlockInhabitants();
                }

                this.Arm();
                return;
            }

            if (policy.ListenForEnter)
            {
                this.ListenForEnter();
            }
        }

        public IEnumerator RunStart(EncounterArmingPolicy policy)
        {
            return this.RunStart(policy, null);
        }

        public IEnumerator RunStart(EncounterArmingPolicy policy, IRoomArmingView roomView)
        {
            this.AttachView(roomView);

            if (this.HasBegun || policy.StartOnEnable || !policy.ListenForEnter)
            {
                yield break;
            }

            // Additive loads place the module at the origin before ModuleStreamer snaps
            // it onto the chain. Checking IsPlayerInside that same frame false-triggers
            // against the Hub player — wait for align to settle first.
            var frames = policy.SettleFramesBeforeInsideCheck;
            for (var i = 0; i < frames; i++)
            {
                yield return null;
            }

            if (!this.HasBegun
                && this.view != null
                && this.view.InhabitantsUnlocked
                && this.view.IsPlayerInside())
            {
                this.Arm();
            }
        }

        public void Wake()
        {
            this.Arm();
        }

        public void NotifyPlayerEntered()
        {
            if (this.view != null && !this.view.InhabitantsUnlocked)
            {
                return;
            }

            var alreadyArmed = this.Phase != EncounterSessionPhase.Dormant;
            this.Arm();
            this.script.OnPlayerEnteredRoom();
            if (alreadyArmed)
            {
                this.PublishCurrentWaveProgress();
            }
        }

        public void Tick(float deltaTime)
        {
            if (this.IsDormant)
            {
                return;
            }

            if (this.Phase != EncounterSessionPhase.Cleared)
            {
                this.script.Tick(deltaTime);
            }

            this.PublishIfCleared();
            this.PublishWaveProgressIfChanged();
        }

        public void PublishIfCleared()
        {
            this.RefreshRoomId();
            if (this.Phase == EncounterSessionPhase.Cleared || this.IsDormant)
            {
                return;
            }

            if (!this.tracker.TryPublishCleared(
                    isCleared: this.script.IsCleared,
                    suppressPublish: this.script.SuppressClearPublish,
                    outcome: this.ClearOutcome))
            {
                return;
            }

            this.Phase = EncounterSessionPhase.Cleared;
            this.ClearedPublished?.Invoke();
        }

        /// <summary>
        /// Publishes one clear even when the script is still fighting or suppressing publish.
        /// A second call does nothing.
        /// </summary>
        public bool DebugForceCleared()
        {
            this.RefreshRoomId();
            if (this.Phase == EncounterSessionPhase.Cleared)
            {
                return false;
            }

            if (!this.tracker.TryPublishCleared(
                    isCleared: true,
                    suppressPublish: false,
                    outcome: this.ClearOutcome))
            {
                return false;
            }

            this.Phase = EncounterSessionPhase.Cleared;
            this.ClearedPublished?.Invoke();
            return true;
        }

        public void OnHostDisabled()
        {
            this.UnsubscribeDeath();
            this.StopListeningForEnter();
            this.PublishWaveProgressHide();
        }

        private void RefreshRoomId()
        {
            if (this.roomIdSource == null)
            {
                return;
            }

            this.tracker.SetRoomId(this.roomIdSource());
        }

        private void Arm()
        {
            if (this.Phase != EncounterSessionPhase.Dormant)
            {
                return;
            }

            // Latch before content so a re-entrant Wake from OnSessionArmed cannot arm twice.
            this.Phase = EncounterSessionPhase.Armed;
            this.tracker.Reset();
            this.script.OnSessionArmed();
            this.PublishIfCleared();
            this.PublishWaveProgressIfChanged();
        }

        private void AttachView(IRoomArmingView roomView)
        {
            if (this.enterListening || roomView == null)
            {
                return;
            }

            this.view = roomView;
        }

        private void ListenForEnter()
        {
            if (this.enterListening || this.view == null)
            {
                return;
            }

            this.view.SubscribeEntered(this.NotifyPlayerEntered);
            this.enterListening = true;
        }

        private void StopListeningForEnter()
        {
            if (!this.enterListening)
            {
                return;
            }

            this.view?.UnsubscribeEntered(this.NotifyPlayerEntered);
            this.enterListening = false;
        }

        private void SubscribeDeath()
        {
            if (this.deathSubscribed || this.bus == null)
            {
                return;
            }

            this.subscribedBus = this.bus;
            this.subscribedBus.Subscribe<DiedSignal>(this.OnDied);
            this.deathSubscribed = true;
        }

        private void UnsubscribeDeath()
        {
            if (!this.deathSubscribed)
            {
                return;
            }

            this.subscribedBus?.Unsubscribe<DiedSignal>(this.OnDied);
            this.subscribedBus = null;
            this.deathSubscribed = false;
        }

        private void OnDied(DiedSignal signal)
        {
            if (!this.tracker.TryConsumeDeath(signal))
            {
                return;
            }

            this.script.OnCombatantDied();
            this.PublishIfCleared();
            this.PublishWaveProgressIfChanged();
        }

        private void PublishCurrentWaveProgress()
        {
            if (this.bus == null || this.script is not IWaveProgressSource source)
            {
                return;
            }

            if (!source.TryCopyWaveProgress(out var progress))
            {
                return;
            }

            this.hasWaveProgress = true;
            this.lastWaveProgress = progress;
            this.PublishWaveProgress(progress);
        }

        private void PublishWaveProgressIfChanged()
        {
            if (this.bus == null || this.script is not IWaveProgressSource source)
            {
                return;
            }

            if (!source.TryCopyWaveProgress(out var progress))
            {
                return;
            }

            if (this.hasWaveProgress && progress.Equals(this.lastWaveProgress))
            {
                return;
            }

            this.hasWaveProgress = true;
            this.lastWaveProgress = progress;
            this.PublishWaveProgress(progress);
        }

        private void PublishWaveProgressHide()
        {
            if (this.bus == null || this.script is not IWaveProgressSource)
            {
                return;
            }

            if (this.hasWaveProgress && !this.lastWaveProgress.Show)
            {
                return;
            }

            var total = this.hasWaveProgress ? this.lastWaveProgress.Total : 0;
            var hidden = WaveProgress.Hidden(total);
            this.hasWaveProgress = true;
            this.lastWaveProgress = hidden;
            this.PublishWaveProgress(hidden);
        }

        private void PublishWaveProgress(WaveProgress progress)
        {
            this.RefreshRoomId();
            this.bus.Publish(new WaveProgressSignal
            {
                RoomId = this.tracker.RoomId,
                Completed = progress.ClearedCount,
                Total = progress.Total,
                Show = progress.Show,
            });
        }
    }
}

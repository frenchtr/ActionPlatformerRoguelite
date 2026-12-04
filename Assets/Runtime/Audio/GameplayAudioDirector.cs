using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    /// <summary>
    /// Signal-driven audio reactions. Owns no <see cref="AudioSource"/>; all playback goes
    /// through <see cref="IAudioService"/>. Cue assets are assigned in the inspector.
    /// Combat ownership routing lands with the critical-cue pass.
    /// </summary>
    public sealed class GameplayAudioDirector : MonoBehaviour
    {
        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [Header("Stingers")]
        [SerializeField]
        private SoundCue roomCleared;

        [SerializeField]
        private SoundCue bossStarted;

        [SerializeField]
        private SoundCue runDeathStinger;

        [SerializeField]
        private SoundCue runVictoryStinger;

        [Header("Progression")]
        [SerializeField]
        private SoundCue levelUpChime;

        [SerializeField]
        private SoundCue offeringTaken;

        private IAudioService audio;
        private ISignalBus bus;
        private ISignalScope scope;
        private bool bossMixActive;
        private bool runEndMixActive;

        /// <summary>
        /// Test and boot seam for injecting fakes without serialized assets.
        /// </summary>
        public void Bind(IAudioService audioService, ISignalBus signalBus)
        {
            this.TearDownSubscriptions();
            this.audio = audioService;
            this.bus = signalBus;
            this.Subscribe();
        }

        private void OnEnable()
        {
            this.audio ??= this.audioService;
            this.bus ??= this.signalBus != null
                ? this.signalBus
                : ApplicationManager.Instance?.Service?.SignalBus;
            this.Subscribe();
        }

        private void OnDisable()
        {
            this.TearDownSubscriptions();
        }

        private void Subscribe()
        {
            if (this.bus == null || this.scope != null)
            {
                return;
            }

            this.scope = this.bus.CreateScope();
            this.scope.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.scope.Subscribe<BossEncounterStartedSignal>(this.OnBossStarted);
            this.scope.Subscribe<RunEndedSignal>(this.OnRunEnded);
            this.scope.Subscribe<LevelUpSignal>(this.OnLevelUp);
            this.scope.Subscribe<OfferingTakenSignal>(this.OnOfferingTaken);
            this.scope.Subscribe<RoomEnteredSignal>(this.OnRoomEntered);
        }

        private void TearDownSubscriptions()
        {
            this.scope?.Dispose();
            this.scope = null;
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            this.Play(this.roomCleared);
        }

        private void OnBossStarted(BossEncounterStartedSignal signal)
        {
            this.bossMixActive = true;
            this.audio?.TransitionTo(AudioSnapshotId.Boss);
            this.Play(this.bossStarted);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.runEndMixActive = true;
            this.audio?.TransitionTo(AudioSnapshotId.RunEnd);
            this.Play(signal.Outcome == RunOutcome.Victory
                ? this.runVictoryStinger
                : this.runDeathStinger);
        }

        private void OnLevelUp(LevelUpSignal signal)
        {
            if (!this.runEndMixActive)
            {
                this.audio?.TransitionTo(AudioSnapshotId.Paused);
            }

            this.Play(this.levelUpChime);
        }

        private void OnOfferingTaken(OfferingTakenSignal signal)
        {
            this.Play(this.offeringTaken);
        }

        private void OnRoomEntered(RoomEnteredSignal signal)
        {
            if (this.bossMixActive && !this.runEndMixActive)
            {
                this.bossMixActive = false;
                this.audio?.TransitionTo(AudioSnapshotId.Gameplay);
            }
        }

        private void Play(SoundCue cue)
        {
            this.audio?.Play(cue);
        }
    }
}

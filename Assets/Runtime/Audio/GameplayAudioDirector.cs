using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.InteractPrompt;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    /// <summary>
    /// Signal-driven audio reactions. Owns no <see cref="AudioSource"/>; all playback goes
    /// through <see cref="IAudioService"/>. Cue assets are assigned in the inspector.
    /// </summary>
    public sealed class GameplayAudioDirector : MonoBehaviour
    {
        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptablePlayerService playerService;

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

        [SerializeField]
        private SoundCue shopPurchase;

        [SerializeField]
        private SoundCue shopDeny;

        [SerializeField]
        private SoundCue heal;

        [Header("World")]
        [SerializeField]
        private SoundCue doorOpen;

        [SerializeField]
        private SoundCue doorClose;

        [SerializeField]
        private SoundCue interactAccept;

        [Header("UI")]
        [SerializeField]
        private SoundCue screenOpen;

        [SerializeField]
        private SoundCue screenClose;

        [Header("Ambience Beds")]
        [SerializeField]
        private SoundCue hubBed;

        [SerializeField]
        private SoundCue dungeonBed;

        [SerializeField]
        private SoundCue shopBed;

        [SerializeField]
        private SoundCue bossBed;

        [Header("Music")]
        [SerializeField]
        private SoundCue bossMusic;

        [Header("Combat")]
        [SerializeField]
        private SoundCue hitConfirm;

        [SerializeField]
        private SoundCue playerHurt;

        [SerializeField]
        private SoundCue playerDeath;

        [SerializeField]
        private SoundCue enemyDeath;

        [SerializeField]
        private SoundCue abilityCast;

        [SerializeField]
        private SoundCue enemyTelegraph;

        [SerializeField]
        private SoundCue impactSlash;

        [SerializeField]
        private SoundCue impactCharge;

        [SerializeField]
        private SoundCue impactSlam;

        [SerializeField]
        private SoundCue impactBeam;

        [SerializeField]
        private SoundCue impactWarp;

        private IAudioService audio;
        private ISignalBus bus;
        private IPlayerService players;
        private ISignalScope scope;
        private bool bossMixActive;
        private bool runEndMixActive;
        private SoundCue activeBed;
        private SoundCue activeMusic;

        /// <summary>
        /// Test and boot seam for injecting fakes without serialized assets.
        /// </summary>
        public void Bind(IAudioService audioService, ISignalBus signalBus, IPlayerService playerService = null)
        {
            this.TearDownSubscriptions();
            this.audio = audioService;
            this.bus = signalBus;
            this.players = playerService ?? this.playerService;
            this.Subscribe();
        }

        private void OnEnable()
        {
            this.audio ??= this.audioService;
            this.players ??= this.playerService;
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
            this.scope.Subscribe<DamagedSignal>(this.OnDamaged);
            this.scope.Subscribe<DiedSignal>(this.OnDied);
            this.scope.Subscribe<AbilityCastSignal>(this.OnAbilityCast);
            this.scope.Subscribe<EnemyAttackPhaseSignal>(this.OnEnemyAttackPhase);
            this.scope.Subscribe<DoorOpeningSignal>(this.OnDoorOpening);
            this.scope.Subscribe<DoorClosingSignal>(this.OnDoorClosing);
            this.scope.Subscribe<HealedSignal>(this.OnHealed);
            this.scope.Subscribe<ShopPurchaseFailedSignal>(this.OnShopPurchaseFailed);
            this.scope.Subscribe<UiPauseChangedSignal>(this.OnUiPauseChanged);
            this.scope.Subscribe<InteractAcceptedSignal>(this.OnInteractAccepted);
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
            this.PlayBed(this.bossBed ?? this.dungeonBed);
            this.PlayMusic(this.bossMusic);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.runEndMixActive = true;
            this.audio?.TransitionTo(AudioSnapshotId.RunEnd);
            this.StopBed();
            this.StopMusic();
            this.Play(signal.Outcome == RunOutcome.Victory
                ? this.runVictoryStinger
                : this.runDeathStinger);
        }

        private void OnLevelUp(LevelUpSignal signal)
        {
            // Snapshot ducking belongs to UiPauseChanged when a pausing overlay actually opens.
            // Level-up alone must not leave the mix stuck on Paused with no UI to restore it.
            this.Play(this.levelUpChime);
        }

        private void OnOfferingTaken(OfferingTakenSignal signal)
        {
            if (signal.Source == RunChoiceSource.Shop)
            {
                this.Play(this.shopPurchase != null ? this.shopPurchase : this.offeringTaken);
                return;
            }

            this.Play(this.offeringTaken);
        }

        private void OnRoomEntered(RoomEnteredSignal signal)
        {
            if (this.bossMixActive && !this.runEndMixActive)
            {
                this.bossMixActive = false;
                this.audio?.TransitionTo(AudioSnapshotId.Gameplay);
            }

            if (this.runEndMixActive)
            {
                return;
            }

            var roomType = signal.Room != null ? signal.Room.RoomType : RoomType.Horde;
            this.PlayBed(this.ResolveBed(roomType));

            if (roomType == RoomType.Boss)
            {
                this.PlayMusic(this.bossMusic);
            }
            else
            {
                this.StopMusic();
            }
        }

        private void OnDamaged(DamagedSignal signal)
        {
            var targetIsPlayer = this.IsPlayer(signal.Target);
            var sourceIsPlayer = IsPlayerDamageSource(signal.Source);

            if (targetIsPlayer)
            {
                this.Play(this.playerHurt);
                return;
            }

            if (sourceIsPlayer)
            {
                this.Play(this.hitConfirm);
            }
        }

        private void OnDied(DiedSignal signal)
        {
            if (this.IsPlayer(signal.Target))
            {
                this.Play(this.playerDeath);
                return;
            }

            this.Play(this.enemyDeath);
        }

        private void OnAbilityCast(AbilityCastSignal signal)
        {
            this.Play(this.abilityCast);
        }

        private void OnEnemyAttackPhase(EnemyAttackPhaseSignal signal)
        {
            if (signal.Phase == AttackExecutionPhase.Telegraph)
            {
                this.Play(this.enemyTelegraph);
                return;
            }

            if (signal.Phase != AttackExecutionPhase.Active)
            {
                return;
            }

            this.Play(this.ResolveImpactCue(signal.MoveId));
        }

        private void OnDoorOpening(DoorOpeningSignal signal)
        {
            this.Play(this.doorOpen);
        }

        private void OnDoorClosing(DoorClosingSignal signal)
        {
            this.Play(this.doorClose);
        }

        private void OnHealed(HealedSignal signal)
        {
            if (!this.IsPlayer(signal.Target) || signal.Amount <= 0f)
            {
                return;
            }

            this.Play(this.heal);
        }

        private void OnShopPurchaseFailed(ShopPurchaseFailedSignal signal)
        {
            this.Play(this.shopDeny);
        }

        private void OnUiPauseChanged(UiPauseChangedSignal signal)
        {
            if (this.runEndMixActive)
            {
                return;
            }

            if (signal.IsPaused)
            {
                this.audio?.TransitionTo(AudioSnapshotId.Paused);
                this.Play(this.screenOpen);
                return;
            }

            this.Play(this.screenClose);
            this.audio?.TransitionTo(this.bossMixActive ? AudioSnapshotId.Boss : AudioSnapshotId.Gameplay);
        }

        private void OnInteractAccepted(InteractAcceptedSignal signal)
        {
            this.Play(this.interactAccept);
        }

        private SoundCue ResolveImpactCue(CombatMoveId moveId)
        {
            return moveId switch
            {
                CombatMoveId.MeleeSlash => this.impactSlash,
                CombatMoveId.ChargeAttack => this.impactCharge,
                CombatMoveId.GroundSlam => this.impactSlam,
                CombatMoveId.LeapSlam => this.impactSlam,
                CombatMoveId.SlamBarrage => this.impactSlam,
                CombatMoveId.BeamAttack => this.impactBeam,
                CombatMoveId.Warp => this.impactWarp,
                _ => this.impactSlash,
            };
        }

        private SoundCue ResolveBed(RoomType roomType)
        {
            return roomType switch
            {
                RoomType.Hub => this.hubBed ?? this.dungeonBed,
                RoomType.Shop => this.shopBed ?? this.hubBed ?? this.dungeonBed,
                RoomType.Boss => this.bossBed ?? this.dungeonBed,
                RoomType.Gate => this.dungeonBed,
                _ => this.dungeonBed,
            };
        }

        private void PlayBed(SoundCue next)
        {
            if (next == null || ReferenceEquals(this.activeBed, next))
            {
                return;
            }

            if (this.activeBed != null)
            {
                this.audio?.Stop(this.activeBed);
            }

            this.activeBed = next;
            this.audio?.Play(next);
        }

        private void StopBed()
        {
            if (this.activeBed == null)
            {
                return;
            }

            this.audio?.Stop(this.activeBed);
            this.activeBed = null;
        }

        private void PlayMusic(SoundCue next)
        {
            if (next == null || ReferenceEquals(this.activeMusic, next))
            {
                return;
            }

            if (this.activeMusic != null)
            {
                this.audio?.Stop(this.activeMusic);
            }

            this.activeMusic = next;
            this.audio?.Play(next);
        }

        private void StopMusic()
        {
            if (this.activeMusic == null)
            {
                return;
            }

            this.audio?.Stop(this.activeMusic);
            this.activeMusic = null;
        }

        private bool IsPlayer(IHasHealth target)
        {
            var player = this.players != null ? this.players.Player : null;
            return player != null && ReferenceEquals(target, player.Health);
        }

        private static bool IsPlayerDamageSource(IDamageSource source)
        {
            return source is AttackModule or AbilityCasterModule;
        }

        private void Play(SoundCue cue)
        {
            this.audio?.Play(cue);
        }
    }
}

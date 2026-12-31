using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Application;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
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
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio
{
    /// <summary>
    /// Signal-driven audio reactions. Owns no <see cref="AudioSource"/>; all playback goes
    /// through <see cref="IAudioService"/>. Cue assets are assigned in the inspector.
    /// </summary>
    public sealed class GameplayAudioDirector : MonoBehaviour
    {
        private const float DefaultMusicCrossfadeSeconds = 1.5f;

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

        [SerializeField]
        private SoundCue eliteVictoryStinger;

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
        [Tooltip("Hub Music-bus loop (APR-113). Assign clip on Hub Music cue when sourced.")]
        [SerializeField]
        private SoundCue hubMusic;

        [Tooltip("Combat encounter Music bed (APR-111). Horde/Elite; Gate uses this until design says otherwise. Keep distinct from Boss Music.")]
        [SerializeField]
        private SoundCue encounterMusic;

        [Tooltip("Calm Music bed for Shop/Event (APR-111).")]
        [SerializeField]
        private SoundCue calmMusic;

        [Tooltip("Epic boss Music bed. Hard-cuts on BossEncounterStarted; must use a different clip than Encounter Music.")]
        [SerializeField]
        private SoundCue bossMusic;

        [Tooltip("Music crossfade length for room approach / room-type changes (APR-111).")]
        [SerializeField]
        [Min(0f)]
        private float musicCrossfadeSeconds = DefaultMusicCrossfadeSeconds;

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
        private bool victoryFanfarePlayed;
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
            this.scope.Subscribe<BossVictoryFanfareRequestedSignal>(this.OnVictoryFanfareRequested);
            this.scope.Subscribe<EliteVictoryFanfareRequestedSignal>(this.OnEliteVictoryFanfareRequested);
            this.scope.Subscribe<RunEndedSignal>(this.OnRunEnded);
            this.scope.Subscribe<HubChromeAvailabilityChangedSignal>(this.OnHubChromeAvailabilityChanged);
            this.scope.Subscribe<LevelUpSignal>(this.OnLevelUp);
            this.scope.Subscribe<BoonGrantedSignal>(this.OnBoonGranted);
            this.scope.Subscribe<OfferingResolvedSignal>(this.OnOfferingResolved);
            this.scope.Subscribe<RoomEnteredSignal>(this.OnRoomEntered);
            this.scope.Subscribe<RoomApproachSignal>(this.OnRoomApproach);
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
            if (signal.SuppressClearFanfare)
            {
                return;
            }

            this.Play(this.roomCleared);
        }

        private void OnBossStarted(BossEncounterStartedSignal signal)
        {
            this.bossMixActive = true;
            this.audio?.TransitionTo(AudioSnapshotId.Boss);
            this.Play(this.bossStarted);
            this.PlayBed(this.bossBed ?? this.dungeonBed);
            this.ApplyMusic(this.bossMusic, allowCrossfade: false);
        }

        private void OnVictoryFanfareRequested(BossVictoryFanfareRequestedSignal signal)
        {
            this.victoryFanfarePlayed = true;
            this.Play(this.runVictoryStinger);
        }

        private void OnEliteVictoryFanfareRequested(EliteVictoryFanfareRequestedSignal signal)
        {
            this.Play(this.eliteVictoryStinger);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.runEndMixActive = true;
            this.audio?.TransitionTo(AudioSnapshotId.RunEnd);
            this.StopBed();
            this.ApplyMusic(null, allowCrossfade: false);
            if (signal.Outcome == RunOutcome.Victory)
            {
                if (!this.victoryFanfarePlayed)
                {
                    this.Play(this.runVictoryStinger);
                }
            }
            else
            {
                this.Play(this.runDeathStinger);
            }

            this.victoryFanfarePlayed = false;
        }

        /// <summary>
        /// Death recovery and trailing-hub rebase publish hub chrome available. That is the
        /// reliable "back in hub" cue — RoomEntered may not fire when the player is placed
        /// already inside the hub trigger after a reload.
        /// </summary>
        private void OnHubChromeAvailabilityChanged(HubChromeAvailabilityChangedSignal signal)
        {
            if (!signal.IsAvailable)
            {
                return;
            }

            this.ExitRunEndMix();
            this.ApplyHubBeds();
        }

        private void OnLevelUp(LevelUpSignal signal)
        {
            // Snapshot ducking belongs to UiPauseChanged when a pausing overlay actually opens.
            // Level-up alone must not leave the mix stuck on Paused with no UI to restore it.
            this.Play(this.levelUpChime);
        }

        private void OnBoonGranted(BoonGrantedSignal signal)
        {
            if (signal.Source == RunChoiceSource.Shop)
            {
                this.Play(this.shopPurchase != null ? this.shopPurchase : this.offeringTaken);
                return;
            }

            this.Play(this.offeringTaken);
        }

        private void OnOfferingResolved(OfferingResolvedSignal signal)
        {
            if (signal.GrantedBoon)
            {
                return;
            }

            this.Play(this.offeringTaken);
        }

        private void OnRoomEntered(RoomEnteredSignal signal)
        {
            // Run-end mix must not stick across hub recovery / the next run. Clear it on enter
            // (and via hub chrome) so beds and Music restart.
            this.ExitRunEndMix();

            if (this.bossMixActive)
            {
                this.bossMixActive = false;
                this.audio?.TransitionTo(AudioSnapshotId.Gameplay);
            }

            var roomType = signal.Room != null ? signal.Room.RoomType : RoomType.Horde;
            this.ApplyRoomBeds(roomType, allowMusicCrossfade: false);
        }

        private void OnRoomApproach(RoomApproachSignal signal)
        {
            if (this.runEndMixActive || this.bossMixActive)
            {
                return;
            }

            var roomType = signal.Room != null
                ? signal.Room.RoomType
                : signal.RoomType;

            // Approach only drives Music; ambience still swaps on enter.
            this.ApplyMusic(this.ResolveMusic(roomType), allowCrossfade: true);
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

            var impact = this.ResolveImpactCue(signal.MoveId);
            if (impact != null)
            {
                this.Play(impact);
            }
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

            // Living Well and other regen offerings tick Heal every frame. The sting is for a discrete heal.
            if (signal.Source is IVitalRegen)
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

        /// <summary>
        /// Clears the sticky run-end silence gate and restores the Gameplay snapshot.
        /// </summary>
        private void ExitRunEndMix()
        {
            if (!this.runEndMixActive)
            {
                return;
            }

            this.runEndMixActive = false;
            this.bossMixActive = false;
            this.audio?.TransitionTo(AudioSnapshotId.Gameplay);
        }

        private void OnInteractAccepted(InteractAcceptedSignal signal)
        {
            this.Play(this.interactAccept);
        }

        private void ApplyRoomBeds(RoomType roomType, bool allowMusicCrossfade)
        {
            if (roomType == RoomType.Home)
            {
                this.ApplyHubBeds();
                return;
            }

            this.PlayBed(this.ResolveBed(roomType));
            this.ApplyMusic(this.ResolveMusic(roomType), allowMusicCrossfade);
        }

        /// <summary>
        /// Hub uses Music-bus hubMusic when a clip is assigned; otherwise falls back to hub ambience
        /// so the space is not silent before the loop is sourced (APR-113).
        /// </summary>
        private void ApplyHubBeds()
        {
            if (HasPlayableResource(this.hubMusic))
            {
                // Music replaces the harsh hub ambience until design adds a soft under-bed.
                this.StopBed();
                this.ApplyMusic(this.hubMusic, allowCrossfade: false);
                return;
            }

            this.PlayBed(this.ResolveBed(RoomType.Home));
            this.ApplyMusic(null, allowCrossfade: false);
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
                CombatMoveId.RangedShot => null,
                _ => this.impactSlash,
            };
        }

        private SoundCue ResolveBed(RoomType roomType)
        {
            return roomType switch
            {
                RoomType.Home => this.hubBed ?? this.dungeonBed,
                RoomType.Shop => this.shopBed ?? this.hubBed ?? this.dungeonBed,
                RoomType.Rest => this.shopBed ?? this.hubBed ?? this.dungeonBed,
                RoomType.Boss => this.bossBed ?? this.dungeonBed,
                RoomType.Gate => this.dungeonBed,
                _ => this.dungeonBed,
            };
        }

        /// <summary>
        /// Provisional room-type → Music bed map (APR-111). Gate uses encounter until Travis picks
        /// combat vs dungeon. Unassigned cues yield silence; SFX still run.
        /// </summary>
        private SoundCue ResolveMusic(RoomType roomType)
        {
            return roomType switch
            {
                RoomType.Home => this.hubMusic,
                RoomType.Boss => this.bossMusic,
                RoomType.Shop => this.calmMusic,
                RoomType.Rest => this.calmMusic,
                RoomType.Event => this.calmMusic,
                RoomType.Gate => this.encounterMusic,
                RoomType.Horde => this.encounterMusic,
                RoomType.Elite => this.encounterMusic,
                _ => this.encounterMusic,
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

        private void ApplyMusic(SoundCue next, bool allowCrossfade)
        {
            if (!HasPlayableResource(next))
            {
                next = null;
            }

            if (ReferenceEquals(this.activeMusic, next))
            {
                return;
            }

            var duration = allowCrossfade ? this.musicCrossfadeSeconds : 0f;
            if (duration > 0f && (this.activeMusic != null || next != null))
            {
                this.audio?.Crossfade(next, duration);
                this.activeMusic = next;
                return;
            }

            if (this.activeMusic != null)
            {
                this.audio?.Stop(this.activeMusic);
            }

            this.activeMusic = next;
            if (next != null)
            {
                this.audio?.Play(next);
            }
        }

        private static bool HasPlayableResource(SoundCue cue)
        {
            return cue != null && cue.Resource != null;
        }

        private bool IsPlayer(IHasHealth target)
        {
            var player = this.players != null ? this.players.Player : null;
            var health = VitalsAccess.PlayerHealth(player);
            return health != null && ReferenceEquals(target, health);
        }

        private static bool IsPlayerDamageSource(IDamageSource source)
        {
            return source is WeaponModule or AbilityCasterModule;
        }

        private void Play(SoundCue cue)
        {
            this.audio?.Play(cue);
        }
    }
}

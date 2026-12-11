using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.CombatImpact;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Hold-block defense with chip, plus timed-block arming against the shared pre-impact
    /// defense window. No stamina. Does not implement parry or riposte.
    /// <para>
    /// APR-144 owns the Block input + chip baseline; APR-145 owns arming
    /// <see cref="FullBlockArmed"/> when Block starts inside the pre-impact window and is
    /// held through impact for 100% mitigation of that armed attack.
    /// </para>
    /// </summary>
    public class BlockModule : CharacterModule, IIncomingDamageMitigator, IBlockTuning
    {
        [SerializeField]
        [Range(0f, 1f)]
        [Tooltip("Fraction of incoming damage applied while hold-blocking (chip). 0.5 = half damage.")]
        private float chipDamageFraction = 0.5f;

        [SerializeField]
        private DefenseSuccessFlash successFlash;

        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private SoundCue blockStartCue;

        [SerializeField]
        private SoundCue timedBlockCue;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private HealthBehaviour health;

        private bool registeredMitigator;

        private bool wasBlocking;

        private IPreImpactDefenseWindowSource armedAgainst;

        private Func<IPreImpactDefenseWindowSource[]> windowSourcesFinder;

        private bool chipBaselineCaptured;
        private float baselineChipDamageFraction;

        public override int Priority => 15;

        /// <summary>
        /// True while the Block input is held and gameplay input is not locked.
        /// </summary>
        public bool IsBlocking { get; private set; }

        /// <summary>
        /// When true at impact while <see cref="IsBlocking"/>, damage from the armed attack
        /// (or any hit if armed without a specific source) is fully mitigated.
        /// </summary>
        public bool FullBlockArmed { get; set; }

        /// <summary>
        /// Fraction of hit damage that still applies while hold-blocking (chip cost of turtling).
        /// </summary>
        public float ChipDamageFraction
        {
            get => this.chipDamageFraction;
            set => this.chipDamageFraction = Mathf.Clamp01(value);
        }

        public void CaptureBaseline()
        {
            if (this.chipBaselineCaptured)
            {
                return;
            }

            this.baselineChipDamageFraction = this.chipDamageFraction;
            this.chipBaselineCaptured = true;
        }

        public void SetBaseline(float chipDamageFraction)
        {
            this.chipDamageFraction = Mathf.Clamp01(chipDamageFraction);
            this.baselineChipDamageFraction = this.chipDamageFraction;
            this.chipBaselineCaptured = true;
        }

        public void ResetTuning()
        {
            this.CaptureBaseline();
            if (!this.chipBaselineCaptured)
            {
                return;
            }

            this.chipDamageFraction = this.baselineChipDamageFraction;
        }

        /// <summary>
        /// Optional override for discovering telegraphed attacks in the pre-impact window.
        /// Defaults to <see cref="FindObjectsByType{T}"/> of <see cref="AICombatBehaviourBase"/>.
        /// </summary>
        public Func<IPreImpactDefenseWindowSource[]> WindowSourcesFinder
        {
            get => this.windowSourcesFinder;
            set => this.windowSourcesFinder = value;
        }

        private void Awake()
        {
            this.health = this.GetComponent<HealthBehaviour>()
                ?? this.GetComponentInChildren<HealthBehaviour>(true);

            if (this.successFlash == null)
            {
                this.successFlash = this.GetComponent<DefenseSuccessFlash>()
                    ?? this.GetComponentInChildren<DefenseSuccessFlash>(true);
            }

            this.CaptureBaseline();
        }

        private void OnEnable()
        {
            this.TryRegisterMitigator();
        }

        private void OnDisable()
        {
            this.UnregisterMitigator();
            this.IsBlocking = false;
            this.wasBlocking = false;
            this.ClearTimedBlockArm();
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            this.TryRegisterMitigator();
            if (this.AttackIsCommitted())
            {
                this.ReleaseForAttackCommitment();
                return;
            }

            var rules = this.GetComponent<BoonRulesBehaviour>();
            if (rules != null && rules.IsLocked(VerbLock.Block))
            {
                this.IsBlocking = false;
                this.wasBlocking = false;
                this.ClearTimedBlockArm();
                return;
            }

            this.IsBlocking = context.Command.BlockHeld;

            if (this.IsBlocking && !this.wasBlocking)
            {
                this.audioService?.Play(this.blockStartCue);
            }

            if (this.IsBlocking)
            {
                if (context.Command.BlockDown)
                {
                    this.TryArmTimedBlockFromWindows();
                }
            }
            else
            {
                this.ClearTimedBlockArm();
            }

            this.wasBlocking = this.IsBlocking;
        }

        /// <summary>
        /// Arms a timed block against a source currently in its pre-impact defense window.
        /// </summary>
        public bool TryArmTimedBlock(IPreImpactDefenseWindowSource source)
        {
            if (source == null || !source.IsInPreImpactDefenseWindow)
            {
                return false;
            }

            this.armedAgainst = source;
            this.FullBlockArmed = true;
            return true;
        }

        public void ClearTimedBlockArm()
        {
            this.armedAgainst = null;
            this.FullBlockArmed = false;
        }

        /// <summary>
        /// Drops a held block for the rest of a committed swing. The swing stays hittable.
        /// </summary>
        public void ReleaseForAttackCommitment()
        {
            this.IsBlocking = false;
            this.wasBlocking = false;
            this.ClearTimedBlockArm();
        }

        public float MitigateIncomingDamage(IDamageSource source, float amount, IDamageType type)
        {
            if (!this.isActiveAndEnabled || !this.IsBlocking || amount <= 0f)
            {
                return amount;
            }

            // Rear hits ignore hold-block chip and timed-block full mitigation (APR-231).
            if (BackstabDamage.IsBehind(source, this))
            {
                return amount;
            }

            if (this.FullBlockArmed && this.MatchesArmedSource(source))
            {
                this.PlayTimedBlockSuccess(source, amount);
                this.ClearTimedBlockArm();
                return 0f;
            }

            return amount * Mathf.Clamp01(this.chipDamageFraction);
        }

        private bool AttackIsCommitted()
        {
            var weapon = this.GetComponent<WeaponModule>();
            return weapon != null && weapon.isActiveAndEnabled && weapon.IsCommitted;
        }

        private void PlayTimedBlockSuccess(IDamageSource source, float preMitigationAmount)
        {
            this.audioService?.Play(this.timedBlockCue);
            var pos = this.transform.position + Vector3.up;
            if (source is Component sourceComponent)
            {
                pos = sourceComponent.transform.position + Vector3.up;
            }

            this.successFlash?.PlayTimedBlock(pos);

            ISignalBus bus = this.signalBus;
            bus?.Publish(new CombatImpactSignal
            {
                Kind = CombatImpactKind.TimedBlock,
                Source = source,
                Target = this.health,
                Amount = preMitigationAmount,
                WorldPosition = pos,
            });
        }

        private void TryArmTimedBlockFromWindows()
        {
            var sources = this.ResolveWindowSources();
            if (sources == null)
            {
                return;
            }

            for (var i = 0; i < sources.Length; i++)
            {
                if (this.TryArmTimedBlock(sources[i]))
                {
                    return;
                }
            }
        }

        private IPreImpactDefenseWindowSource[] ResolveWindowSources()
        {
            if (this.windowSourcesFinder != null)
            {
                return this.windowSourcesFinder();
            }

            return FindObjectsByType<AICombatBehaviourBase>(FindObjectsSortMode.None);
        }

        private bool MatchesArmedSource(IDamageSource source)
        {
            // Manual FullBlockArmed (APR-144 seam / tests) with no specific attacker → full block any hit.
            if (this.armedAgainst == null)
            {
                return true;
            }

            if (source == null)
            {
                return false;
            }

            if (ReferenceEquals(source, this.armedAgainst))
            {
                return true;
            }

            if (source is Component sourceComponent && this.armedAgainst is Component armedComponent)
            {
                return sourceComponent.transform.root == armedComponent.transform.root;
            }

            return false;
        }

        private void TryRegisterMitigator()
        {
            if (this.registeredMitigator || this.health?.Health == null)
            {
                return;
            }

            this.health.Health.AddDamageMitigator(this);
            this.registeredMitigator = true;
        }

        private void UnregisterMitigator()
        {
            if (!this.registeredMitigator || this.health?.Health == null)
            {
                this.registeredMitigator = false;
                return;
            }

            this.health.Health.RemoveDamageMitigator(this);
            this.registeredMitigator = false;
        }
    }
}

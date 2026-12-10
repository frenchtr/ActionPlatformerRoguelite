using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MeleeDefense;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Sim driver for the weapon cast. The prefab owns the pipeline; this module owns
    /// the attack button, facing lock, loadout numbers, and the damage source.
    /// </summary>
    public sealed class WeaponModule : CharacterModule, IWeaponLoadout, IDamageSource, IAbilityFacing, IAbilitySuppression
    {
        public const float MinimumRecoveryDuration = 0.05f;

        [SerializeField]
        private Ability.Ability ability;

        [SerializeField]
        private float damage = 14f;

        [SerializeField]
        private float riposteDamageMultiplier = RiposteDamage.DefaultMultiplier;

        private Stat damageStat;
        private bool isEvolved;
        private bool baselinesCaptured;
        private float baselineDamage;
        private float baselineRiposte;
        private float baselineActiveDuration;
        private float baselineRecoveryDuration;
        private Vector3 baselineHitboxSize;
        private float baselineForwardOffset;
        private float baselineImpactShake;
        private int swingFacingSign = 1;
        private ActiveWindowDelivery window;
        private TimedRecovery recovery;
        private ForwardBoxResolver resolver;
        private SwingDamageEffect damageEffect;
        private SwingFeedback feedback;
        private ImpactShakeEffect impactShake;

        public override int Priority => 30;

        public IStat Damage => this.damageStat;

        public bool IsEvolved => this.isEvolved;

        public bool IsAttacking => this.ability != null && this.ability.State == AbilityState.Firing;

        public int FacingSign { get; private set; } = 1;

        public bool IsSuppressed { get; private set; }

        public float RiposteDamageMultiplier => this.riposteDamageMultiplier;

        public Ability.Ability ActiveAbility => this.ability;

        /// <summary>
        /// Seconds until the hit pose, then the follow-through after it.
        /// The hit pose arrives as the active window closes.
        /// </summary>
        public bool TryCopySwingTiming(out float secondsUntilImpact, out float followThrough)
        {
            this.ResolveRefs();
            if (this.ability == null || this.ability.State == AbilityState.Idle)
            {
                secondsUntilImpact = 0f;
                followThrough = 0f;
                return false;
            }

            WeaponSwingClock.Copy(
                this.ability.State,
                this.ability.PhaseTimeRemaining,
                this.window != null ? this.window.Remaining : 0f,
                this.window != null ? this.window.Duration : 0f,
                out secondsUntilImpact,
                out followThrough);
            return true;
        }

        private void Awake()
        {
            this.ResolveRefs();
            this.EnsureStat();
            this.CaptureBaselines();
        }

        private void OnDestroy()
        {
            if (this.damageStat != null)
            {
                this.damageStat.Changed -= this.OnDamageChanged;
            }
        }

        public void AddDamageBonus(float amount)
        {
            if (this.damageStat == null || amount <= 0f)
            {
                return;
            }

            this.damageStat.Base += amount;
        }

        public void Evolve(float damageBonus)
        {
            this.isEvolved = true;
        }

        public void ReduceRecoveryDuration(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            this.ResolveRefs();
            this.CaptureBaselines();
            if (this.recovery == null)
            {
                return;
            }

            this.recovery.SetDuration(Mathf.Max(MinimumRecoveryDuration, this.recovery.Duration - amount));
        }

        public void AddActiveDuration(float amount)
        {
            if (amount == 0f)
            {
                return;
            }

            this.ResolveRefs();
            this.CaptureBaselines();
            if (this.window == null)
            {
                return;
            }

            this.window.SetDuration(Mathf.Max(0f, this.window.Duration + amount));
        }

        public void AddHitboxSize(float additive)
        {
            this.ResolveRefs();
            this.CaptureBaselines();
            this.resolver?.AddHitboxSize(additive);
        }

        public void AddForwardReach(float amount)
        {
            this.ResolveRefs();
            this.CaptureBaselines();
            this.resolver?.AddForwardReach(amount);
        }

        public void AddRiposteMultiplier(float amount)
        {
            if (amount == 0f)
            {
                return;
            }

            this.ResolveRefs();
            this.CaptureBaselines();
            this.riposteDamageMultiplier = Mathf.Max(0f, this.riposteDamageMultiplier + amount);
            if (this.damageEffect != null)
            {
                this.damageEffect.RiposteMultiplier = this.riposteDamageMultiplier;
            }
        }

        /// <summary>
        /// Replaces the swing baselines with a starting-weapon profile.
        /// Later <see cref="Reset"/> calls restore this profile, not the prefab numbers.
        /// Riposte stays on the weapon prefab.
        /// </summary>
        public void ApplyStartingProfile(
            float damage,
            float activeDuration,
            float recoveryDuration,
            Vector3 hitboxSize,
            float hitboxForwardOffset,
            float impactShake)
        {
            this.ResolveRefs();
            this.CaptureBaselines();
            this.isEvolved = false;
            this.EnsureStat();

            var nextDamage = Mathf.Max(0f, damage);
            var nextActive = Mathf.Max(0f, activeDuration);
            var nextRecovery = Mathf.Max(MinimumRecoveryDuration, recoveryDuration);
            var nextSize = new Vector3(
                Mathf.Max(0f, hitboxSize.x),
                Mathf.Max(0f, hitboxSize.y),
                Mathf.Max(0f, hitboxSize.z));
            var nextForward = Mathf.Max(0f, hitboxForwardOffset);
            var nextShake = Mathf.Max(0f, impactShake);

            this.damageStat.ClearModifiers();
            this.damageStat.Base = nextDamage;
            this.window?.SetDuration(nextActive);
            this.recovery?.SetDuration(nextRecovery);
            if (this.resolver != null)
            {
                this.resolver.HitboxSize = nextSize;
                this.resolver.ForwardOffset = nextForward;
            }

            if (this.impactShake != null)
            {
                this.impactShake.Force = nextShake;
            }

            this.baselineDamage = nextDamage;
            this.baselineActiveDuration = nextActive;
            this.baselineRecoveryDuration = nextRecovery;
            this.baselineHitboxSize = nextSize;
            this.baselineForwardOffset = nextForward;
            this.baselineImpactShake = nextShake;
        }

        public void Reset()
        {
            this.ResolveRefs();
            this.CaptureBaselines();
            this.isEvolved = false;
            this.EnsureStat();
            this.damageStat.ClearModifiers();
            this.damageStat.Base = this.baselineDamage;
            this.riposteDamageMultiplier = this.baselineRiposte;
            this.window?.SetDuration(this.baselineActiveDuration);
            this.recovery?.SetDuration(this.baselineRecoveryDuration);
            if (this.resolver != null)
            {
                this.resolver.HitboxSize = this.baselineHitboxSize;
                this.resolver.ForwardOffset = this.baselineForwardOffset;
            }

            if (this.damageEffect != null)
            {
                this.damageEffect.RiposteMultiplier = this.riposteDamageMultiplier;
            }

            if (this.impactShake != null)
            {
                this.impactShake.Force = this.baselineImpactShake;
            }
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            this.ResolveRefs();
            this.EnsureStat();
            var incoming = context.FacingSign < 0 ? -1 : 1;
            this.FacingSign = incoming;
            this.IsSuppressed = context.SuppressAttack;

            var wasFiring = this.IsAttacking;
            if (wasFiring)
            {
                context.LockFacing = true;
                context.FacingSign = this.swingFacingSign;
            }

            if (context.Command.AttackDown && this.ability?.Trigger != null)
            {
                this.ability.Trigger.Pull();
            }

            var entered = !wasFiring && this.IsAttacking;
            if (entered)
            {
                this.swingFacingSign = incoming;
                context.LockFacing = true;
                context.FacingSign = this.swingFacingSign;
                this.feedback?.Begin(this.gameObject);
            }

            this.ability?.Tick(context.DeltaTime);

            if (wasFiring || entered)
            {
                this.ShowSwing();
            }

            if ((wasFiring || entered) && !this.IsAttacking)
            {
                this.feedback?.End();
            }
        }

        private void ShowSwing()
        {
            if (this.feedback == null || this.resolver == null)
            {
                return;
            }

            var volume = this.resolver.ResolveVolume(this.transform.position, this.swingFacingSign);
            this.feedback.Show(volume.Center, volume.Size);
        }

        private void ResolveRefs()
        {
            if (this.ability == null)
            {
                this.ability = this.GetComponent<Ability.Ability>() ?? this.GetComponentInChildren<Ability.Ability>(true);
            }

            var host = this.ability != null ? this.ability.gameObject : this.gameObject;
            this.window = host.GetComponent<ActiveWindowDelivery>();
            this.recovery = host.GetComponent<TimedRecovery>();
            this.resolver = host.GetComponent<ForwardBoxResolver>();
            this.damageEffect = host.GetComponent<SwingDamageEffect>();
            this.feedback = host.GetComponent<SwingFeedback>();
            this.impactShake = host.GetComponent<ImpactShakeEffect>();
        }

        private void EnsureStat()
        {
            if (this.damageStat != null)
            {
                return;
            }

            var initial = this.damageEffect != null ? this.damageEffect.Damage : this.damage;
            this.damageStat = new Stat();
            this.damageStat.Changed += this.OnDamageChanged;
            this.damageStat.Base = initial;
            if (this.damageEffect != null)
            {
                this.riposteDamageMultiplier = this.damageEffect.RiposteMultiplier;
            }
        }

        private void OnDamageChanged()
        {
            if (this.damageEffect != null && this.damageStat != null)
            {
                this.damageEffect.Damage = this.damageStat.Value;
            }
        }

        private void CaptureBaselines()
        {
            if (this.baselinesCaptured)
            {
                return;
            }

            this.baselineDamage = this.damageEffect != null ? this.damageEffect.Damage : this.damage;
            this.baselineRiposte = this.damageEffect != null
                ? this.damageEffect.RiposteMultiplier
                : this.riposteDamageMultiplier;
            this.baselineActiveDuration = this.window != null ? this.window.Duration : 0.12f;
            this.baselineRecoveryDuration = this.recovery != null ? this.recovery.Duration : 0.23f;
            this.baselineHitboxSize = this.resolver != null ? this.resolver.HitboxSize : new Vector3(2f, 1.6f, 1.5f);
            this.baselineForwardOffset = this.resolver != null ? this.resolver.ForwardOffset : 1.3f;
            this.baselineImpactShake = this.impactShake != null ? this.impactShake.Force : 0f;
            this.baselinesCaptured = true;
        }
    }
}

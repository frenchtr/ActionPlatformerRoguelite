using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MeleeDefense;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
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
        private ChargeOnHoldTrigger charge;
        private BowShot bowShot;
        private BowDrawFeedback drawFeedback;
        private BowPresentation bowPresentation;
        private BowFeedbackAudio bowAudio;
        private BowHeldProps heldProps;
        private bool attackHeld;
        private bool bowEquipped;
        private bool meleeRemembered;
        private Ability.Ability meleeAbility;
        private GameObject meleeRoot;
        private GameObject bowInstance;
        private float baselineMaxDraw = 0.75f;
        private float baselineMinDamageFraction = 0.35f;
        private float baselineMinSpeed = 8f;
        private float baselineMaxSpeed = 24f;
        private float baselineLifetime = 0.6f;
        private Vector3 baselineArrowSize = new(0.4f, 0.4f, 0.6f);

        public override int Priority => 30;

        public IStat Damage => this.damageStat;

        public bool IsEvolved => this.isEvolved;

        public bool IsAttacking => this.ability != null && this.ability.State == AbilityState.Firing;

        public bool IsDrawing => this.charge != null && this.charge.IsHolding;

        public float DrawCharge => this.charge != null ? this.charge.ChargeLevel : 0f;

        public float DrawSecondsRemaining => this.charge == null
            ? 0f
            : Mathf.Max(0f, this.charge.MaxChargeSeconds * (1f - this.charge.ChargeLevel));

        public bool UsesBow => this.bowEquipped;

        public AnimationClip RangedAttackClip => this.bowPresentation != null ? this.bowPresentation.LooseClip : null;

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
            if (this.window != null)
            {
                this.window.SetDuration(Mathf.Max(0f, this.window.Duration + amount));
                return;
            }

            this.charge?.SetMaxChargeSeconds(this.charge.MaxChargeSeconds + amount);
        }

        public void AddHitboxSize(float additive)
        {
            this.ResolveRefs();
            this.CaptureBaselines();
            if (this.resolver != null)
            {
                this.resolver.AddHitboxSize(additive);
                return;
            }

            this.bowShot?.AddHitboxSize(additive);
        }

        public void AddForwardReach(float amount)
        {
            this.ResolveRefs();
            this.CaptureBaselines();
            if (this.resolver != null)
            {
                this.resolver.AddForwardReach(amount);
                return;
            }

            this.bowShot?.AddSpeed(amount);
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
            this.bowEquipped = false;
        }

        /// <summary>
        /// Swaps the melee cast for the bow, or restores the melee cast, then applies the profile.
        /// </summary>
        public void Equip(StartingWeaponDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            if (definition.Attack == StartingWeaponAttack.Bow)
            {
                this.EquipBow(definition);
                return;
            }

            this.EquipMelee(definition);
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
            if (this.damageEffect != null)
            {
                this.damageEffect.RiposteMultiplier = this.riposteDamageMultiplier;
            }

            if (this.bowEquipped)
            {
                this.charge?.SetMaxChargeSeconds(this.baselineMaxDraw);
                this.recovery?.SetDuration(this.baselineRecoveryDuration);
                if (this.bowShot != null)
                {
                    this.bowShot.MinDamageFraction = this.baselineMinDamageFraction;
                    this.bowShot.MinSpeed = this.baselineMinSpeed;
                    this.bowShot.MaxSpeed = this.baselineMaxSpeed;
                    this.bowShot.Lifetime = this.baselineLifetime;
                    this.bowShot.HitboxSize = this.baselineArrowSize;
                }

                if (this.impactShake != null)
                {
                    this.impactShake.Force = this.baselineImpactShake;
                }

                return;
            }

            this.window?.SetDuration(this.baselineActiveDuration);
            this.recovery?.SetDuration(this.baselineRecoveryDuration);
            if (this.resolver != null)
            {
                this.resolver.HitboxSize = this.baselineHitboxSize;
                this.resolver.ForwardOffset = this.baselineForwardOffset;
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

            this.DriveAttack(context);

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

            this.drawFeedback?.Present(this.FacingSign, context.DeltaTime);
        }

        private void DriveAttack(CharacterSimulationContext context)
        {
            var trigger = this.ability?.Trigger;
            if (trigger == null)
            {
                return;
            }

            if (context.Command.AttackCancelled)
            {
                if (trigger is ChargeOnHoldTrigger cancelled)
                {
                    cancelled.Cancel();
                }

                this.attackHeld = false;
                return;
            }

            var chargeHold = trigger as ChargeOnHoldTrigger;
            var canStart = this.ability.State == AbilityState.Idle
                && !context.SuppressAttack
                && (chargeHold == null || !chargeHold.IsHolding);
            var started = false;
            if (canStart && (context.Command.AttackDown || (context.Command.AttackHeld && !this.attackHeld)))
            {
                trigger.Pull();
                started = true;
                this.bowAudio?.PlayDraw();
            }

            var released = this.attackHeld && !context.Command.AttackHeld;
            if (started && !context.Command.AttackHeld)
            {
                released = true;
            }

            if (released)
            {
                trigger.Release();
            }

            this.attackHeld = context.Command.AttackHeld;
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

        private void EquipBow(StartingWeaponDefinition definition)
        {
            this.RememberMelee();
            this.SetMeleeActive(false);
            if (this.bowInstance == null)
            {
                this.bowInstance = this.CreateBow(definition.BowPrefab);
            }
            else
            {
                this.bowInstance.SetActive(true);
            }

            var bowAbility = this.bowInstance.GetComponent<Ability.Ability>()
                ?? this.bowInstance.GetComponentInChildren<Ability.Ability>(true);
            bowAbility?.AutoBindFromSiblings();
            this.ability = bowAbility;
            this.ResolveRefs();
            this.heldProps?.Show(this.transform);
            this.ApplyBowProfile(definition);
            this.bowEquipped = true;
        }

        private void EquipMelee(StartingWeaponDefinition definition)
        {
            if (this.bowInstance != null)
            {
                this.bowInstance.GetComponent<BowHeldProps>()?.Restore();
                DestroyObject(this.bowInstance);
                this.bowInstance = null;
            }

            this.bowEquipped = false;
            if (this.meleeAbility != null)
            {
                this.ability = this.meleeAbility;
                this.SetMeleeActive(true);
            }

            this.ResolveRefs();
            this.ApplyStartingProfile(
                definition.Damage,
                definition.ActiveDuration,
                definition.RecoveryDuration,
                definition.HitboxSize,
                definition.HitboxForwardOffset,
                definition.ImpactShake);
        }

        private void ApplyBowProfile(StartingWeaponDefinition definition)
        {
            this.ResolveRefs();
            this.CaptureBaselines();
            this.isEvolved = false;
            this.EnsureStat();

            var nextDamage = Mathf.Max(0f, definition.Damage);
            var nextRecovery = Mathf.Max(MinimumRecoveryDuration, definition.RecoveryDuration);
            var nextDraw = Mathf.Max(0f, definition.MaxDrawSeconds);
            var nextFraction = Mathf.Clamp01(definition.MinDamageFraction);
            var nextMinSpeed = Mathf.Max(0f, definition.MinArrowSpeed);
            var nextMaxSpeed = Mathf.Max(nextMinSpeed, definition.MaxArrowSpeed);
            var nextLifetime = Mathf.Max(0f, definition.ArrowLifetime);
            var nextSize = new Vector3(
                Mathf.Max(0f, definition.HitboxSize.x),
                Mathf.Max(0f, definition.HitboxSize.y),
                Mathf.Max(0f, definition.HitboxSize.z));
            var nextShake = Mathf.Max(0f, definition.ImpactShake);

            this.damageStat.ClearModifiers();
            this.damageStat.Base = nextDamage;
            this.recovery?.SetDuration(nextRecovery);
            this.charge?.SetMaxChargeSeconds(nextDraw);
            if (this.bowShot != null)
            {
                this.bowShot.MinDamageFraction = nextFraction;
                this.bowShot.MinSpeed = nextMinSpeed;
                this.bowShot.MaxSpeed = nextMaxSpeed;
                this.bowShot.Lifetime = nextLifetime;
                this.bowShot.HitboxSize = nextSize;
            }

            if (this.impactShake != null)
            {
                this.impactShake.Force = nextShake;
            }

            this.baselineDamage = nextDamage;
            this.baselineRecoveryDuration = nextRecovery;
            this.baselineMaxDraw = nextDraw;
            this.baselineMinDamageFraction = nextFraction;
            this.baselineMinSpeed = nextMinSpeed;
            this.baselineMaxSpeed = nextMaxSpeed;
            this.baselineLifetime = nextLifetime;
            this.baselineArrowSize = nextSize;
            this.baselineImpactShake = nextShake;
        }

        private void RememberMelee()
        {
            if (this.meleeRemembered)
            {
                return;
            }

            this.ResolveRefs();
            this.meleeAbility = this.ability;
            this.meleeRoot = this.ability != null ? this.ability.gameObject : this.gameObject;
            this.meleeRemembered = true;
        }

        private void SetMeleeActive(bool active)
        {
            if (this.meleeRoot == null)
            {
                return;
            }

            if (this.meleeRoot != this.gameObject)
            {
                this.meleeRoot.SetActive(active);
                return;
            }

            var behaviours = this.meleeRoot.GetComponents<MonoBehaviour>();
            for (var i = 0; i < behaviours.Length; i++)
            {
                var behaviour = behaviours[i];
                if (behaviour == null || behaviour is WeaponModule || !IsMeleeCastComponent(behaviour))
                {
                    continue;
                }

                behaviour.enabled = active;
            }
        }

        private static bool IsMeleeCastComponent(MonoBehaviour behaviour)
        {
            return behaviour is Ability.Ability
                or PressTrigger
                or SuppressedCondition
                or FacingAim
                or ForwardBoxResolver
                or ActiveWindowDelivery
                or TimedRecovery
                or SwingDamageEffect
                or SwingFeedback
                or ImpactShakeEffect;
        }

        private GameObject CreateBow(GameObject prefab)
        {
            var parent = this.meleeRoot != null
                && this.meleeRoot != this.gameObject
                && this.meleeRoot.transform.parent != null
                ? this.meleeRoot.transform.parent
                : this.transform;
            GameObject instance;
            if (prefab != null)
            {
                instance = Object.Instantiate(prefab, parent);
                instance.name = prefab.name;
            }
            else
            {
                instance = new GameObject("Bow");
                instance.transform.SetParent(parent, false);
                WeaponCast.PopulateBow(instance);
            }

            return instance;
        }

        private static void DestroyObject(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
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
            this.charge = host.GetComponent<ChargeOnHoldTrigger>();
            this.bowShot = host.GetComponent<BowShot>();
            this.drawFeedback = host.GetComponent<BowDrawFeedback>();
            this.bowPresentation = host.GetComponent<BowPresentation>();
            this.bowAudio = host.GetComponent<BowFeedbackAudio>();
            this.heldProps = host.GetComponent<BowHeldProps>();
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

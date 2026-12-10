using System.Collections.Generic;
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

        public const float DefaultHeavyHoldSeconds = 0.18f;

        [SerializeField]
        private Ability.Ability ability;

        [SerializeField]
        private Transform weaponsRoot;

        [SerializeField]
        private float damage = 14f;

        [SerializeField]
        private float riposteDamageMultiplier = RiposteDamage.DefaultMultiplier;

        [SerializeField]
        private float heavyHoldSeconds = DefaultHeavyHoldSeconds;

        private Stat damageStat;
        private bool isEvolved;
        private bool baselinesCaptured;
        private float baselineDamage;
        private float baselineRiposte;
        private float baselineWindupDuration;
        private float baselineActiveDuration;
        private float baselineRecoveryDuration;
        private Vector3 baselineHitboxSize;
        private float baselineForwardOffset;
        private float baselineImpactShake;
        private int swingFacingSign = 1;
        private ActiveWindowDelivery window;
        private TimedWindup windup;
        private TimedRecovery recovery;
        private ForwardBoxResolver resolver;
        private SwingDamageEffect damageEffect;
        private SwingFeedback feedback;
        private ImpactShakeEffect impactShake;
        private HeavySwing heavySwing;
        private bool attackPending;
        private float attackHeldSeconds;
        private bool heavyCast;
        private float restoreWindup;
        private float restoreActive;
        private float restoreRecovery;
        private Vector3 restoreHitbox;
        private float restoreForward;
        private float restoreShake;
        private readonly List<HeldPropLoadout> presentations = new();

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
        /// Destroys the current weapon under <see cref="weaponsRoot"/> and instances <paramref name="prefab"/>.
        /// Swing baselines and defense tuning are captured from that instance.
        /// A <see cref="HeldPropLoadout"/> on the prefab replaces the meshes in the knight's slots.
        /// </summary>
        public void Equip(GameObject prefab)
        {
            if (prefab == null)
            {
                return;
            }

            this.attackPending = false;
            this.attackHeldSeconds = 0f;
            this.heavyCast = false;
            var parent = this.ResolveWeaponsRoot();
            this.RestorePresentation();
            this.ClearWeaponChildren(parent);

            var instance = Object.Instantiate(prefab, parent, false);
            instance.name = prefab.name;
            var equipped = instance.GetComponent<Ability.Ability>()
                ?? instance.GetComponentInChildren<Ability.Ability>(true);
            if (equipped == null)
            {
                DestroyObject(instance);
                return;
            }

            equipped.AutoBindFromSiblings();
            equipped.OwnerOverride = instance;
            this.ability = equipped;
            this.isEvolved = false;
            this.baselinesCaptured = false;
            this.ResolveRefs();
            this.EnsureStat();
            this.CaptureBaselines();
            if (this.damageStat != null)
            {
                this.damageStat.ClearModifiers();
                this.damageStat.Base = this.baselineDamage;
            }

            if (this.damageEffect != null)
            {
                this.damageEffect.RiposteMultiplier = this.baselineRiposte;
            }

            this.ApplyDefense(instance);
            this.ShowPresentation(instance);
        }

        public void Reset()
        {
            this.ResolveRefs();
            this.CaptureBaselines();
            this.attackPending = false;
            this.attackHeldSeconds = 0f;
            this.heavyCast = false;
            if (this.damageEffect != null)
            {
                this.damageEffect.HeavyDamageBonus = 0f;
            }

            this.isEvolved = false;
            this.EnsureStat();
            this.damageStat.ClearModifiers();
            this.damageStat.Base = this.baselineDamage;
            this.riposteDamageMultiplier = this.baselineRiposte;
            this.windup?.SetDuration(this.baselineWindupDuration);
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
            this.ConsiderAttack(context);

            // Windup weapons enter the hit inside Tick. Capture facing after that,
            // or a left-facing swing locks to the default right sign.
            this.ability?.Tick(context.DeltaTime);
            if (this.heavyCast && (this.ability == null || this.ability.State == AbilityState.Idle))
            {
                this.RestoreLightSwing();
            }

            var firing = this.IsAttacking;
            if (!wasFiring && firing)
            {
                this.swingFacingSign = incoming;
                this.feedback?.Begin(this.gameObject);
            }

            if (firing)
            {
                context.LockFacing = true;
                context.FacingSign = this.swingFacingSign;
                this.FacingSign = this.swingFacingSign;
                this.ShowSwing();
            }
            else if (wasFiring)
            {
                this.feedback?.End();
            }
        }

        private void ConsiderAttack(CharacterSimulationContext context)
        {
            if (this.ability?.Trigger == null)
            {
                this.attackPending = false;
                return;
            }

            if (context.SuppressAttack || this.ability.State != AbilityState.Idle)
            {
                this.attackPending = false;
                return;
            }

            var command = context.Command;
            if (command.AttackDown && !command.AttackHeld)
            {
                this.attackPending = false;
                this.BeginLight();
                return;
            }

            if (command.AttackDown && command.AttackHeld)
            {
                this.attackPending = true;
                this.attackHeldSeconds = 0f;
            }

            if (!this.attackPending)
            {
                return;
            }

            if (command.AttackReleased)
            {
                this.attackPending = false;
                this.BeginLight();
                return;
            }

            if (!command.AttackHeld)
            {
                this.attackPending = false;
                return;
            }

            this.attackHeldSeconds += Mathf.Max(0f, context.DeltaTime);
            if (this.attackHeldSeconds >= this.heavyHoldSeconds)
            {
                this.attackPending = false;
                this.BeginHeavy();
            }
        }

        private void BeginLight()
        {
            this.ability.Trigger.Pull();
        }

        private void BeginHeavy()
        {
            if (this.heavySwing == null)
            {
                this.BeginLight();
                return;
            }

            this.CaptureBaselines();
            this.restoreWindup = this.windup != null ? this.windup.Duration : 0f;
            this.restoreActive = this.window != null ? this.window.Duration : 0f;
            this.restoreRecovery = this.recovery != null ? this.recovery.Duration : 0f;
            this.restoreHitbox = this.resolver != null ? this.resolver.HitboxSize : Vector3.zero;
            this.restoreForward = this.resolver != null ? this.resolver.ForwardOffset : 0f;
            this.restoreShake = this.impactShake != null ? this.impactShake.Force : 0f;
            this.heavyCast = true;

            this.windup?.SetDuration(this.heavySwing.WindupDuration + (this.restoreWindup - this.baselineWindupDuration));
            this.window?.SetDuration(this.heavySwing.ActiveDuration + (this.restoreActive - this.baselineActiveDuration));
            this.recovery?.SetDuration(Mathf.Max(
                MinimumRecoveryDuration,
                this.heavySwing.RecoveryDuration + (this.restoreRecovery - this.baselineRecoveryDuration)));

            if (this.resolver != null)
            {
                var size = this.heavySwing.HitboxSize + (this.restoreHitbox - this.baselineHitboxSize);
                size.x = Mathf.Max(0f, size.x);
                size.y = Mathf.Max(0f, size.y);
                size.z = Mathf.Max(0f, size.z);
                this.resolver.HitboxSize = size;
                this.resolver.ForwardOffset = this.heavySwing.ForwardOffset + (this.restoreForward - this.baselineForwardOffset);
            }

            if (this.impactShake != null)
            {
                this.impactShake.Force = Mathf.Max(
                    0f,
                    this.heavySwing.ImpactShake + (this.restoreShake - this.baselineImpactShake));
            }

            if (this.damageEffect != null)
            {
                this.damageEffect.HeavyDamageBonus = this.heavySwing.Damage - this.baselineDamage;
            }

            this.ability.Trigger.Pull();
            if (this.ability.State == AbilityState.Idle)
            {
                this.RestoreLightSwing();
            }
        }

        private void RestoreLightSwing()
        {
            if (!this.heavyCast)
            {
                return;
            }

            this.heavyCast = false;
            this.windup?.SetDuration(this.restoreWindup);
            this.window?.SetDuration(this.restoreActive);
            this.recovery?.SetDuration(this.restoreRecovery);
            if (this.resolver != null)
            {
                this.resolver.HitboxSize = this.restoreHitbox;
                this.resolver.ForwardOffset = this.restoreForward;
            }

            if (this.impactShake != null)
            {
                this.impactShake.Force = this.restoreShake;
            }

            if (this.damageEffect != null)
            {
                this.damageEffect.HeavyDamageBonus = 0f;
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

        private Transform ResolveWeaponsRoot()
        {
            if (this.weaponsRoot != null)
            {
                return this.weaponsRoot;
            }

            var found = this.transform.Find("Weapons");
            if (found != null)
            {
                this.weaponsRoot = found;
                return found;
            }

            var created = new GameObject("Weapons");
            created.transform.SetParent(this.transform, false);
            this.weaponsRoot = created.transform;
            return this.weaponsRoot;
        }

        private void RestorePresentation()
        {
            for (var i = 0; i < this.presentations.Count; i++)
            {
                this.presentations[i]?.Restore();
            }

            this.presentations.Clear();
        }

        private void ShowPresentation(GameObject instance)
        {
            var found = instance.GetComponents<HeldPropLoadout>();
            for (var i = 0; i < found.Length; i++)
            {
                found[i].Show(this.transform);
                this.presentations.Add(found[i]);
            }
        }

        private void ClearWeaponChildren(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                DestroyObject(parent.GetChild(i).gameObject);
            }
        }

        private void ApplyDefense(GameObject weaponRoot)
        {
            var defense = weaponRoot.GetComponent<WeaponDefense>();
            if (defense == null)
            {
                return;
            }

            var parry = this.GetComponent<IParryTuning>();
            parry?.SetBaseline(defense.ParryRange);

            var block = this.GetComponent<IBlockTuning>();
            block?.SetBaseline(defense.ChipDamageFraction);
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
            this.windup = host.GetComponent<TimedWindup>();
            this.recovery = host.GetComponent<TimedRecovery>();
            this.resolver = host.GetComponent<ForwardBoxResolver>();
            this.damageEffect = host.GetComponent<SwingDamageEffect>();
            this.feedback = host.GetComponent<SwingFeedback>();
            this.impactShake = host.GetComponent<ImpactShakeEffect>();
            this.heavySwing = host.GetComponent<HeavySwing>();
            this.BindSwipeFeedback();
        }

        /// <summary>
        /// The swipe volume lives on the player. A freshly equipped weapon does not
        /// carry that reference, so an attack would play with no visible volume.
        /// </summary>
        private void BindSwipeFeedback()
        {
            if (this.feedback == null || this.feedback.SwipeFeedback != null)
            {
                return;
            }

            var swipe = this.GetComponent<AttackSwipeFeedback>()
                ?? this.GetComponentInChildren<AttackSwipeFeedback>(true);
            if (swipe != null)
            {
                this.feedback.SwipeFeedback = swipe;
            }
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
            this.baselineWindupDuration = this.windup != null ? this.windup.Duration : 0f;
            this.baselineActiveDuration = this.window != null ? this.window.Duration : 0.12f;
            this.baselineRecoveryDuration = this.recovery != null ? this.recovery.Duration : 0.23f;
            this.baselineHitboxSize = this.resolver != null ? this.resolver.HitboxSize : new Vector3(2f, 1.6f, 1.5f);
            this.baselineForwardOffset = this.resolver != null ? this.resolver.ForwardOffset : 1.3f;
            this.baselineImpactShake = this.impactShake != null ? this.impactShake.Force : 0f;
            this.baselinesCaptured = true;
        }
    }
}

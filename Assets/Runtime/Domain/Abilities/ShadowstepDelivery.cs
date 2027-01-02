using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Runs both Shadowstep stages from the Ability button. Stage 1 is applied by
    /// <see cref="ShadowstepStageCost"/> at commit and leaves the player cloaked.
    /// Stage 2 requires a nearest on-screen enemy in facing and enough mana
    /// before the cast can commit. A successful strike blinks the player behind
    /// that enemy's facing on the XY play plane, faces the enemy, and performs a
    /// guaranteed backstab weapon attack. With no valid foe, Stage 2 does nothing:
    /// mana stays, the cloak stays, and Stage 2 stays ready. A strike breaks the
    /// cloak. A hidden Kill Credit window then grants a charge if the marked
    /// enemy dies before that window ends.
    /// </summary>
    public sealed class ShadowstepDelivery : MonoBehaviour, IAbilityDelivery, IAbilityCondition
    {
        [SerializeField]
        private ShadowstepStageCost stageCost;

        [SerializeField]
        private float screenEdgeMargin = 0.12f;

        [SerializeField]
        private float behindOffset = 1.25f;

        [SerializeField]
        [Tooltip("Weapon damage used when the owner has no WeaponModule, such as in tests.")]
        private float fallbackWeaponDamage = 14f;

        [SerializeField]
        private Camera viewCamera;

        public ShadowstepStageCost StageCost
        {
            get => this.stageCost != null ? this.stageCost : this.stageCost = this.GetComponent<ShadowstepStageCost>();
            set => this.stageCost = value;
        }

        public float ScreenEdgeMargin
        {
            get => this.screenEdgeMargin;
            set => this.screenEdgeMargin = Mathf.Max(0f, value);
        }

        public float BehindOffset
        {
            get => this.behindOffset;
            set => this.behindOffset = Mathf.Max(0f, value);
        }

        public float FallbackWeaponDamage
        {
            get => this.fallbackWeaponDamage;
            set => this.fallbackWeaponDamage = Mathf.Max(0f, value);
        }

        public Camera ViewCamera
        {
            get => this.viewCamera;
            set => this.viewCamera = value;
        }

        public bool IsCloaked => this.StageCost != null && this.StageCost.IsCloaked;

        public bool Evaluate(AbilityContext context)
        {
            var cost = this.StageCost;
            if (cost == null || !cost.IsCloaked)
            {
                return true;
            }

            return this.FindTarget(context) != null;
        }

        public IHasHealth LastMarkedTarget { get; private set; }

        public Vector3 LastBlinkDestination { get; private set; }

        public int StrikeCount { get; private set; }

        public int MissCount { get; private set; }

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            var cost = this.StageCost;
            cost?.ClearCastCostSnapshot();
            if (cost == null || cost.CastStage != ShadowstepCastStage.Strike)
            {
                onComplete?.Invoke();
                return;
            }

            var owner = context?.Owner;
            if (owner == null)
            {
                onComplete?.Invoke();
                return;
            }

            var target = this.FindTarget(context);
            if (target == null)
            {
                this.MissCount++;
                onComplete?.Invoke();
                return;
            }

            this.LastMarkedTarget = target;
            this.StrikeCount++;
            this.BlinkBehind(owner, target);
            this.ArmKillCredit(owner, target);
            var killed = this.ApplyWeaponStrike(owner, context, target);
            applyEffects?.Invoke();
            var rules = owner.GetComponent<BoonRulesBehaviour>()
                ?? owner.GetComponentInParent<BoonRulesBehaviour>();
            if (rules == null || !rules.Has(BoonRuleId.QuietBlade))
            {
                cost.BreakCloak();
            }

            this.ResolveKillCredit();
            if (killed && rules != null && rules.Has(BoonRuleId.KillingVeil))
            {
                cost.Recloak();
            }

            onComplete?.Invoke();
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
            this.ResolveKillCredit();
        }

        public void Stop(AbilityContext context)
        {
        }

        private void BlinkBehind(GameObject owner, IHasHealth target)
        {
            var targetTransform = target is Component component ? component.transform : null;
            var targetPosition = targetTransform != null ? targetTransform.position : owner.transform.position;
            var ownerPosition = owner.transform.position;
            var targetFacing = ResolveFacingSign(target);
            var behindSide = -targetFacing;
            var destination = new Vector3(
                targetPosition.x + (behindSide * this.behindOffset),
                ownerPosition.y,
                ownerPosition.z);
            this.LastBlinkDestination = destination;

            var movement = owner.GetComponent<CharacterMovementController>()
                ?? owner.GetComponentInParent<CharacterMovementController>();
            if (movement != null)
            {
                movement.TeleportTo(destination);
                movement.SetFacingSign(targetFacing);
                return;
            }

            owner.transform.position = destination;
        }

        private bool ApplyWeaponStrike(GameObject owner, AbilityContext context, IHasHealth target)
        {
            if (target?.Health == null)
            {
                return false;
            }

            var weapon = owner.GetComponent<WeaponModule>()
                ?? owner.GetComponentInParent<WeaponModule>();
            var source = weapon != null ? (IDamageSource)weapon : context?.Caster;
            var amount = this.ResolveStrikeDamage(owner, weapon);
            if (amount <= 0f)
            {
                return false;
            }

            var rules = owner.GetComponent<BoonRulesBehaviour>()
                ?? owner.GetComponentInParent<BoonRulesBehaviour>();
            if (rules != null)
            {
                amount = rules.ModifyWeaponHit(new WeaponHitQuery
                {
                    Damage = amount,
                    BodiesHit = 1,
                    IsBehind = true,
                    IsCloaked = true,
                    FromShadowstepStrike = true,
                    Target = target,
                });
            }

            target.Health.TakeDamage(source, amount, DamageTypes.Physical);
            return target.Health.Current.Value <= 0f;
        }

        private float ResolveStrikeDamage(GameObject owner, WeaponModule weapon)
        {
            var scaling = AbilityScaling.Find(this);
            if (scaling != null && scaling.TryResolveDamage(owner, out var scaled))
            {
                return scaled;
            }

            var damage = weapon != null && weapon.Damage != null
                ? weapon.Damage.Value
                : this.fallbackWeaponDamage;
            return damage * BackstabDamage.DefaultMultiplier;
        }

        private static int ResolveFacingSign(IHasHealth target)
        {
            if (target is not Component component)
            {
                return 1;
            }

            var movement = component.GetComponent<CharacterMovementController>()
                ?? component.GetComponentInParent<CharacterMovementController>();
            if (movement == null)
            {
                return 1;
            }

            return movement.FacingSign < 0 ? -1 : 1;
        }

        private IHasHealth FindTarget(AbilityContext context)
        {
            var owner = context?.Owner;
            if (owner == null)
            {
                return null;
            }

            this.ResolveAim(context, owner, out var origin, out var facingSign);
            return ShadowstepTargetFinder.FindNearestOnScreenEnemy(
                origin,
                facingSign,
                owner,
                this.ResolveCamera(),
                this.screenEdgeMargin);
        }

        private void ResolveAim(AbilityContext context, GameObject owner, out Vector3 origin, out int facingSign)
        {
            if (context.AimData.Direction.sqrMagnitude > 0f)
            {
                origin = context.AimData.Origin;
                facingSign = context.AimData.Direction.x < 0f ? -1 : 1;
                return;
            }

            var facing = owner.GetComponent<IAbilityFacing>()
                ?? owner.GetComponentInParent<IAbilityFacing>();
            facingSign = facing == null || facing.FacingSign >= 0 ? 1 : -1;
            var aim = this.GetComponent<FacingAim>();
            var height = aim != null ? aim.HeightOffset : 0f;
            origin = owner.transform.position + (Vector3.up * height);
        }

        private void ArmKillCredit(GameObject owner, IHasHealth target)
        {
            var window = KillCreditWindow.Ensure(this.gameObject);
            window?.Arm(owner, target, this.GrantChargeOnKill);
        }

        private void ResolveKillCredit()
        {
            this.GetComponent<KillCreditWindow>()?.Tick(0f);
        }

        private void GrantChargeOnKill()
        {
            this.GetComponent<ChargeCost>()?.GrantCharge();
        }

        private Camera ResolveCamera()
        {
            return this.viewCamera != null ? this.viewCamera : Camera.main;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            this.screenEdgeMargin = Mathf.Max(0f, this.screenEdgeMargin);
            this.behindOffset = Mathf.Max(0f, this.behindOffset);
            this.fallbackWeaponDamage = Mathf.Max(0f, this.fallbackWeaponDamage);
        }
#endif
    }
}

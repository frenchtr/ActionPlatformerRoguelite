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
    /// Stage 2 marks the nearest on-screen enemy in facing, blinks the player behind
    /// that enemy's facing on the XY play plane, faces the enemy, and performs a
    /// guaranteed backstab weapon attack. A miss keeps the cloak and leaves Stage 2
    /// ready. A strike breaks the cloak. A kill resets the Stage 1 cooldown.
    /// </summary>
    public sealed class ShadowstepDelivery : MonoBehaviour, IAbilityDelivery, IPlayerTargetHiding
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

        public bool IsHiddenFromEnemies => this.IsCloaked;

        public IHasHealth LastMarkedTarget { get; private set; }

        public Vector3 LastBlinkDestination { get; private set; }

        public int StrikeCount { get; private set; }

        public int MissCount { get; private set; }

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            var cost = this.StageCost;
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

            var facingSign = context.AimData.Direction.x < 0f ? -1 : 1;
            var target = ShadowstepTargetFinder.FindNearestOnScreenEnemy(
                context.AimData.Origin,
                facingSign,
                owner,
                this.ResolveCamera(),
                this.screenEdgeMargin);

            if (target == null)
            {
                this.MissCount++;
                onComplete?.Invoke();
                return;
            }

            this.LastMarkedTarget = target;
            this.StrikeCount++;
            this.BlinkBehind(owner, target);
            var killed = this.ApplyWeaponStrike(owner, context, target);
            applyEffects?.Invoke();
            cost.BreakCloak();
            if (killed)
            {
                cost.ResetCooldown();
            }

            onComplete?.Invoke();
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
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
            var damage = weapon != null && weapon.Damage != null
                ? weapon.Damage.Value
                : this.fallbackWeaponDamage;
            if (damage <= 0f)
            {
                return false;
            }

            var amount = damage * BackstabDamage.DefaultMultiplier;
            var rules = owner.GetComponent<BoonRulesBehaviour>()
                ?? owner.GetComponentInParent<BoonRulesBehaviour>();
            if (rules != null)
            {
                amount = rules.ModifyWeaponHit(new WeaponHitQuery
                {
                    Damage = amount,
                    BodiesHit = 1,
                    IsBehind = true,
                    Target = target,
                });
            }

            target.Health.TakeDamage(source, amount, null);
            return target.Health.Current.Value <= 0f;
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

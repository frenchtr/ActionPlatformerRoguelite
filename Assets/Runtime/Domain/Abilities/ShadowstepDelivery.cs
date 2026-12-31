using System;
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
    /// it on the XY play plane, faces the enemy, and performs a weapon attack.
    /// A miss keeps the cloak and leaves Stage 2 ready. A strike breaks the cloak.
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
            this.ApplyWeaponStrike(owner, context, target);
            applyEffects?.Invoke();
            cost.BreakCloak();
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

            // Negative when the player stands to the left of the marked enemy.
            var playerSide = ownerPosition.x <= targetPosition.x ? -1 : 1;
            var behindSide = -playerSide;
            var destination = new Vector3(
                targetPosition.x + (behindSide * this.behindOffset),
                ownerPosition.y,
                ownerPosition.z);
            this.LastBlinkDestination = destination;

            var movement = owner.GetComponent<CharacterMovementController>()
                ?? owner.GetComponentInParent<CharacterMovementController>();
            if (movement != null)
            {
                movement.QueueTeleport(destination);
                movement.SetFacingSign(playerSide);
                return;
            }

            owner.transform.position = destination;
        }

        private void ApplyWeaponStrike(GameObject owner, AbilityContext context, IHasHealth target)
        {
            if (target?.Health == null)
            {
                return;
            }

            var weapon = owner.GetComponent<WeaponModule>()
                ?? owner.GetComponentInParent<WeaponModule>();
            var source = weapon != null ? (IDamageSource)weapon : context.Caster;
            if (source == null)
            {
                return;
            }

            var damage = weapon != null && weapon.Damage != null
                ? weapon.Damage.Value
                : this.fallbackWeaponDamage;
            if (damage <= 0f)
            {
                return;
            }

            target.Health.TakeDamage(source, damage, null);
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

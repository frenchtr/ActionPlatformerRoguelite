using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Hooks the resolved enemy, suppresses it, drags it to a point in front of the owner
    /// on the XY play plane, then turns the owner and weapon-attacks for double damage and
    /// stun. The target stays suppressed until the arrival hit resolves. A cast with no
    /// valid target misses and ends at once.
    /// </summary>
    public sealed class GrappleDelivery : MonoBehaviour, IAbilityDelivery, IEffectSource
    {
        [SerializeField]
        [Tooltip("Planar speed the hooked enemy is dragged in at, in units per second.")]
        private float pullSpeed = 22f;

        [SerializeField]
        [Tooltip("Distance in front of the owner where the enemy arrives.")]
        private float arriveDistance = 1.15f;

        [SerializeField]
        private float stunDuration = 1f;

        [SerializeField]
        private ConditionTemplate stunned;

        [SerializeField]
        private float damageMultiplier = 2f;

        [SerializeField]
        [Tooltip("Safety limit that releases the enemy if the arrival swing never ends.")]
        private float arrivalHitTimeout = 2f;

        private bool active;
        private bool arrived;
        private bool strikePending;
        private bool completing;
        private float arrivalElapsed;
        private GameObject owner;
        private IHasHealth target;
        private Transform targetTransform;
        private TargetSuppression suppression;
        private Vector3 destination;
        private Vector3 currentPosition;
        private int facingSign = 1;
        private Action applyEffects;
        private Action onComplete;

        public float PullSpeed
        {
            get => this.pullSpeed;
            set => this.pullSpeed = Mathf.Max(0f, value);
        }

        public float ArriveDistance
        {
            get => this.arriveDistance;
            set => this.arriveDistance = Mathf.Max(0f, value);
        }

        public float StunDuration
        {
            get => this.stunDuration;
            set => this.stunDuration = Mathf.Max(0f, value);
        }

        public ConditionTemplate Stunned => this.stunned;

        public float DamageMultiplier
        {
            get => this.damageMultiplier;
            set => this.damageMultiplier = Mathf.Max(1f, value);
        }

        public float ArrivalHitTimeout
        {
            get => this.arrivalHitTimeout;
            set => this.arrivalHitTimeout = Mathf.Max(0f, value);
        }

        public bool IsPulling => this.active && !this.arrived;

        public bool IsTargetSuppressed => this.suppression != null && this.suppression.IsSuppressed;

        public Vector3 Destination => this.destination;

        public Vector3 HookedPosition => this.targetTransform != null ? this.targetTransform.position : this.currentPosition;

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.completing = false;
            this.active = false;
            this.arrived = false;
            this.strikePending = false;
            this.arrivalElapsed = 0f;
            this.applyEffects = applyEffects;
            this.onComplete = onComplete;
            this.owner = context?.Owner;
            this.facingSign = context != null && context.AimData.Direction.x < 0f ? -1 : 1;

            var aimTarget = context != null ? context.AimData.LockedTarget : null;
            if (aimTarget == null && context?.Targets != null && context.Targets.Count > 0)
            {
                aimTarget = context.Targets[0];
            }

            if (this.owner == null
                || aimTarget == null
                || aimTarget.Health == null
                || aimTarget.Health.Current.Value <= 0f)
            {
                applyEffects?.Invoke();
                this.Finish();
                return;
            }

            this.target = aimTarget;
            this.targetTransform = aimTarget is Component component ? component.transform : null;
            if (this.targetTransform == null)
            {
                applyEffects?.Invoke();
                this.Finish();
                return;
            }

            var ownerPosition = this.owner.transform.position;
            this.destination = new Vector3(
                ownerPosition.x + (this.facingSign * Mathf.Max(0f, this.arriveDistance)),
                ownerPosition.y,
                ownerPosition.z);
            this.currentPosition = new Vector3(
                this.targetTransform.position.x,
                this.targetTransform.position.y,
                this.destination.z);

            this.suppression = TargetSuppression.Acquire(this.targetTransform.gameObject);
            this.suppression?.Suppress();
            this.StopTargetMotion();
            this.active = true;
            applyEffects?.Invoke();
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
            if (!this.active || this.completing)
            {
                return;
            }

            this.applyEffects = applyEffects ?? this.applyEffects;
            this.onComplete = onComplete ?? this.onComplete;
            if (this.target == null
                || this.target.Health == null
                || this.target.Health.Current.Value <= 0f
                || this.targetTransform == null)
            {
                this.Finish();
                return;
            }

            if (this.arrived)
            {
                this.TickArrival(deltaTime);
                return;
            }

            var planar = new Vector3(
                this.destination.x - this.currentPosition.x,
                this.destination.y - this.currentPosition.y,
                0f);
            var distance = planar.magnitude;
            var step = Mathf.Max(0f, this.pullSpeed) * Mathf.Max(0f, deltaTime);
            if (distance <= step || distance <= 0.001f)
            {
                this.currentPosition = this.destination;
                this.ApplyTargetPosition(this.currentPosition);
                this.BeginArrival();
                return;
            }

            this.currentPosition += planar / distance * step;
            this.ApplyTargetPosition(this.currentPosition);
        }

        public void Stop(AbilityContext context)
        {
            if (!this.active)
            {
                this.ReleaseTarget();
                this.completing = false;
                return;
            }

            this.Finish();
        }

        private void BeginArrival()
        {
            this.arrived = true;
            this.arrivalElapsed = 0f;
            this.FaceOwnerTowardTarget();
            this.applyEffects?.Invoke();

            var weapon = this.FindOwnerWeapon();
            this.strikePending = weapon != null
                && weapon.TryPerformGrappleStrike(this.ResolveStrikeMultiplier(weapon), this.stunDuration, this.stunned);
            if (!this.strikePending)
            {
                this.ApplyFallbackStrike(weapon);
                this.Finish();
                return;
            }

            if (weapon.ActiveAbility == null || weapon.ActiveAbility.State == AbilityState.Idle)
            {
                weapon.ClearPendingGrappleStrike();
                this.Finish();
            }
        }

        private void TickArrival(float deltaTime)
        {
            this.arrivalElapsed += Mathf.Max(0f, deltaTime);
            var weapon = this.FindOwnerWeapon();
            var swingDone = weapon == null
                || weapon.ActiveAbility == null
                || weapon.ActiveAbility.State == AbilityState.Idle
                || this.arrivalElapsed >= Mathf.Max(0f, this.arrivalHitTimeout);
            if (!swingDone)
            {
                return;
            }

            weapon?.ClearPendingGrappleStrike();
            this.Finish();
        }

        private void FaceOwnerTowardTarget()
        {
            if (this.owner == null || this.targetTransform == null)
            {
                return;
            }

            var deltaX = this.targetTransform.position.x - this.owner.transform.position.x;
            if (Mathf.Abs(deltaX) <= 0.001f)
            {
                return;
            }

            var sign = deltaX >= 0f ? 1 : -1;
            this.facingSign = sign;
            var movement = this.owner.GetComponent<CharacterMovementController>()
                ?? this.owner.GetComponentInParent<CharacterMovementController>();
            movement?.SetFacingSign(sign);
        }

        private void ApplyFallbackStrike(WeaponModule weapon)
        {
            if (this.target?.Health == null)
            {
                return;
            }

            IDamageSource source = weapon;
            var amount = this.ResolveFallbackDamage(weapon);
            var rules = this.owner != null
                ? this.owner.GetComponent<BoonRulesBehaviour>() ?? this.owner.GetComponentInParent<BoonRulesBehaviour>()
                : null;
            if (rules != null)
            {
                amount = rules.ModifyWeaponHit(new WeaponHitQuery
                {
                    Damage = amount,
                    BodiesHit = 1,
                    FromGrappleStrike = true,
                    Target = this.target,
                });
            }

            if (amount > 0f)
            {
                this.target.Health.TakeDamage(source, amount, DamageType.None);
            }

            StunEffect.Apply(
                this.targetTransform.gameObject,
                this.stunned,
                this,
                this.owner,
                this.stunDuration);
        }

        private float ResolveStrikeMultiplier(WeaponModule weapon)
        {
            var scaled = this.TryResolveScaledDamage(out var damage);
            var weaponDamage = weapon != null && weapon.Damage != null ? weapon.Damage.Value : 0f;
            if (scaled && weaponDamage > 0.0001f)
            {
                return Mathf.Max(1f, damage / weaponDamage);
            }

            return this.damageMultiplier;
        }

        private float ResolveFallbackDamage(WeaponModule weapon)
        {
            if (this.TryResolveScaledDamage(out var scaled))
            {
                return scaled;
            }

            var baseDamage = weapon != null && weapon.Damage != null ? weapon.Damage.Value : 0f;
            return baseDamage * Mathf.Max(1f, this.damageMultiplier);
        }

        private bool TryResolveScaledDamage(out float damage)
        {
            damage = 0f;
            var scaling = AbilityScaling.Find(this);
            if (scaling == null || this.owner == null)
            {
                return false;
            }

            return scaling.TryResolveDamage(this.owner, out damage);
        }

        private WeaponModule FindOwnerWeapon()
        {
            if (this.owner == null)
            {
                return null;
            }

            return this.owner.GetComponent<WeaponModule>()
                ?? this.owner.GetComponentInParent<WeaponModule>()
                ?? this.owner.GetComponentInChildren<WeaponModule>(true);
        }

        private void ApplyTargetPosition(Vector3 position)
        {
            if (this.targetTransform == null)
            {
                return;
            }

            var motion = this.targetTransform.GetComponent<AIMotionModule>()
                ?? this.targetTransform.GetComponentInParent<AIMotionModule>();
            if (motion != null)
            {
                motion.RequestTeleport(position);
            }
            else
            {
                this.targetTransform.position = position;
            }
        }

        private void StopTargetMotion()
        {
            if (this.targetTransform == null)
            {
                return;
            }

            var motion = this.targetTransform.GetComponent<AIMotionModule>()
                ?? this.targetTransform.GetComponentInParent<AIMotionModule>();
            motion?.CancelMotion();
        }

        private void ReleaseTarget()
        {
            this.suppression?.Release();
            this.suppression = null;
        }

        private void Finish()
        {
            if (this.completing)
            {
                return;
            }

            this.completing = true;
            this.ReleaseTarget();
            this.active = false;
            this.arrived = false;
            this.strikePending = false;
            this.target = null;
            this.targetTransform = null;
            this.owner = null;
            var complete = this.onComplete;
            this.onComplete = null;
            this.applyEffects = null;
            complete?.Invoke();
            this.completing = false;
        }
    }
}

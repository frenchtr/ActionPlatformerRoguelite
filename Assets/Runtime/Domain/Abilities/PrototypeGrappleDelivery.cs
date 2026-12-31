using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// PROTOTYPE Grapple: tether the first enemy ahead, suppress and pull them in,
    /// then weapon-attack for double damage and stun on arrival.
    /// </summary>
    public sealed class PrototypeGrappleDelivery : MonoBehaviour, IAbilityDelivery
    {
        [SerializeField]
        [Tooltip("Viewport padding so enemies just off the screen edge can still be hooked.")]
        private float screenEdgeMargin = 0.12f;

        [SerializeField]
        private float pullSpeed = 22f;

        [SerializeField]
        private float arriveDistance = 1.15f;

        [SerializeField]
        private float stunSeconds = 1f;

        private bool active;
        private IHasHealth target;
        private AbilityContext context;
        private Action onComplete;
        private GameObject tether;

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.context = context;
            this.onComplete = onComplete;
            var owner = context?.Owner;
            this.target = owner != null
                ? PrototypeAbilityWorld.FindNearestOnScreenInFacing(owner, this.screenEdgeMargin)
                : null;
            if (this.target == null)
            {
                PrototypeAbilityRuntime.SetPhase("grapple-miss", "no on-screen enemy in facing");
                onComplete?.Invoke();
                return;
            }

            this.active = true;
            PrototypeEnemyLock.Hold(this.target);
            PrototypeAbilityRuntime.SetPhase("grapple-pull", TargetName());
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
            if (!this.active)
            {
                return;
            }

            this.context = context ?? this.context;
            this.onComplete = onComplete ?? this.onComplete;
            var owner = this.context?.Owner;
            var body = this.target as Component;
            if (owner == null || body == null || PrototypeAbilityWorld.IsDead(this.target))
            {
                this.Finish(stun: false);
                return;
            }

            var facing = PrototypeAbilityWorld.FacingSign(owner);
            var dest = owner.transform.position + new Vector3(facing * this.arriveDistance, 0f, 0f);
            dest.y = body.transform.position.y;
            dest.z = body.transform.position.z;
            PrototypeEnemyLock.Hold(this.target);
            PrototypeEnemyLock.PullToward(this.target, dest, this.pullSpeed, Mathf.Max(0f, deltaTime));
            this.DrawTether(owner.transform.position, body.transform.position);

            var distance = Mathf.Abs(body.transform.position.x - owner.transform.position.x);
            PrototypeAbilityRuntime.SetPhase("grapple-pull", $"{TargetName()} dist={distance:0.00}");
            if (distance <= this.arriveDistance + 0.05f)
            {
                this.StrikeArrival(owner);
                this.Finish(stun: true);
            }
        }

        public void Stop(AbilityContext context)
        {
            this.Finish(stun: false);
        }

        private void DrawTether(Vector3 from, Vector3 to)
        {
            if (this.tether == null)
            {
                this.tether = PrototypeAbilityWorld.MakeMarker(
                    "PROTOTYPE Grapple Tether",
                    from,
                    Vector3.one,
                    new Color(0.85f, 0.85f, 0.3f, 0.9f));
            }

            var mid = (from + to) * 0.5f + Vector3.up;
            this.tether.transform.position = mid;
            var length = Mathf.Max(0.2f, Vector3.Distance(from, to));
            this.tether.transform.localScale = new Vector3(length, 0.08f, 0.08f);
        }

        private void StrikeArrival(GameObject owner)
        {
            var body = this.target as Component;
            var movement = owner.GetComponent<CharacterMovementController>()
                ?? owner.GetComponentInParent<CharacterMovementController>();
            if (body != null && movement != null)
            {
                movement.SetFacingSign(body.transform.position.x >= owner.transform.position.x ? 1 : -1);
            }

            PrototypeAbilityRuntime.ArmDoubleAttack(owner);
            PrototypeAbilityRuntime.PerformWeaponAttack(owner);
            PrototypeEnemyLock.Stun(this.target, this.stunSeconds);
            PrototypeAbilityRuntime.SetPhase(
                "grapple-strike",
                $"{TargetName()} double hit + stun {this.stunSeconds:0.0}s");
        }

        private string TargetName()
        {
            var body = this.target as Component;
            return body != null ? body.name : "none";
        }

        private void Finish(bool stun)
        {
            if (!stun && this.target != null)
            {
                PrototypeEnemyLock.Release(this.target);
            }

            if (this.tether != null)
            {
                Destroy(this.tether);
                this.tether = null;
            }

            this.active = false;
            this.target = null;
            var complete = this.onComplete;
            this.context = null;
            this.onComplete = null;
            complete?.Invoke();
        }
    }
}

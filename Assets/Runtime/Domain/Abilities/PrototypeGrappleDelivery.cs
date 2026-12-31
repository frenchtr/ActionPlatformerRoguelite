using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// PROTOTYPE Grapple: tether the first enemy ahead, pull them in, stun on arrival.
    /// </summary>
    public sealed class PrototypeGrappleDelivery : MonoBehaviour, IAbilityDelivery
    {
        [SerializeField]
        private float range = 8f;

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
            this.target = owner != null ? PrototypeAbilityWorld.FindNearestInFacing(owner, this.range) : null;
            if (this.target == null)
            {
                PrototypeAbilityRuntime.SetPhase("grapple-miss", "no enemy in facing range");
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

            var dest = owner.transform.position + Vector3.up * 0f;
            dest.y = body.transform.position.y;
            PrototypeEnemyLock.PullToward(this.target, dest, this.pullSpeed, Mathf.Max(0f, deltaTime));
            this.DrawTether(owner.transform.position, body.transform.position);

            var distance = Mathf.Abs(body.transform.position.x - owner.transform.position.x);
            PrototypeAbilityRuntime.SetPhase("grapple-pull", $"{TargetName()} dist={distance:0.00}");
            if (distance <= this.arriveDistance)
            {
                PrototypeEnemyLock.Stun(this.target, this.stunSeconds);
                PrototypeAbilityRuntime.SetPhase("grapple-stun", $"{TargetName()} {this.stunSeconds:0.0}s");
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

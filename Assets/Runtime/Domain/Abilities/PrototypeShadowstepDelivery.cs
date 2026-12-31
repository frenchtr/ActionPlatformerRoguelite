using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// PROTOTYPE Shadowstep: mark nearest enemy ahead, wait, vanish, blink behind,
    /// next attack deals double. Enemies lose the player while invisible.
    /// </summary>
    public sealed class PrototypeShadowstepDelivery : MonoBehaviour, IAbilityDelivery
    {
        [SerializeField]
        private float range = 7f;

        [SerializeField]
        private float markSeconds = 1f;

        [SerializeField]
        private float behindOffset = 1.25f;

        [SerializeField]
        private float stealthTimeout = 3f;

        private bool active;
        private bool blinked;
        private float timer;
        private IHasHealth target;
        private AbilityContext context;
        private Action onComplete;
        private GameObject marker;
        private CharacterMovementController movement;

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.context = context;
            this.onComplete = onComplete;
            var owner = context?.Owner;
            this.target = owner != null ? PrototypeAbilityWorld.FindNearestInFacing(owner, this.range) : null;
            if (this.target == null)
            {
                PrototypeAbilityRuntime.SetPhase("shadowstep-miss", "no enemy in facing range");
                onComplete?.Invoke();
                return;
            }

            this.movement = owner.GetComponent<CharacterMovementController>()
                ?? owner.GetComponentInParent<CharacterMovementController>();
            this.active = true;
            this.blinked = false;
            this.timer = this.markSeconds;
            this.marker = PrototypeAbilityWorld.MakeMarker(
                "PROTOTYPE Shadowstep Mark",
                (this.target as Component).transform.position + Vector3.up * 2.3f,
                new Vector3(0.35f, 0.35f, 0.35f),
                new Color(0.55f, 0.25f, 0.9f, 0.95f));
            PrototypeAbilityRuntime.SetPhase("shadowstep-mark", TargetName());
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
                this.FinishCast();
                return;
            }

            if (this.marker != null)
            {
                this.marker.transform.position = body.transform.position + Vector3.up * 2.3f;
            }

            this.timer -= Mathf.Max(0f, deltaTime);
            if (!this.blinked)
            {
                PrototypeAbilityRuntime.SetPhase("shadowstep-mark", $"{TargetName()} t={Mathf.Max(0f, this.timer):0.00}");
                if (this.timer > 0f)
                {
                    return;
                }

                this.Blink(owner, body);
                return;
            }

            PrototypeAbilityRuntime.SetPhase(
                "shadowstep-stealth",
                PrototypeAbilityRuntime.NextAttackDoubled ? "next attack x2" : "revealed");
            if (!PrototypeAbilityRuntime.NextAttackDoubled || this.timer <= 0f)
            {
                if (PrototypeAbilityRuntime.NextAttackDoubled)
                {
                    PrototypeAbilityRuntime.SetStealth(owner, false);
                }

                this.FinishCast();
            }
        }

        public void Stop(AbilityContext context)
        {
            var owner = this.context?.Owner;
            if (owner != null)
            {
                PrototypeAbilityRuntime.SetStealth(owner, false);
            }

            this.FinishCast();
        }

        private void Blink(GameObject owner, Component body)
        {
            var enemyFacing = 1;
            var movementController = body.GetComponent<CharacterMovementController>()
                ?? body.GetComponentInParent<CharacterMovementController>();
            if (movementController != null)
            {
                enemyFacing = movementController.FacingSign >= 0 ? 1 : -1;
            }

            var behind = body.transform.position + new Vector3(-enemyFacing * this.behindOffset, 0f, 0f);
            behind.y = owner.transform.position.y;
            this.movement?.QueueTeleport(behind);
            PrototypeAbilityRuntime.SetStealth(owner, true);
            PrototypeAbilityRuntime.ArmDoubleAttack(owner);
            this.blinked = true;
            this.timer = this.stealthTimeout;
            PrototypeAbilityRuntime.SetPhase("shadowstep-blink", $"behind {TargetName()}");
        }

        private string TargetName()
        {
            var body = this.target as Component;
            return body != null ? body.name : "none";
        }

        private void FinishCast()
        {
            if (this.marker != null)
            {
                Destroy(this.marker);
                this.marker = null;
            }

            this.active = false;
            this.blinked = false;
            this.target = null;
            var complete = this.onComplete;
            this.context = null;
            this.onComplete = null;
            complete?.Invoke();
        }
    }
}

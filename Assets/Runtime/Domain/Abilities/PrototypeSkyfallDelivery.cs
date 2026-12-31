using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// PROTOTYPE Skyfall: mark ahead, leave the screen, plunge onto the mark,
    /// damage and knock enemies away. The player is immune.
    /// </summary>
    public sealed class PrototypeSkyfallDelivery : MonoBehaviour, IAbilityDelivery
    {
        private enum Step
        {
            Idle,
            Leap,
            Hang,
            Plunge,
        }

        [SerializeField]
        private float markDistance = 4f;

        [SerializeField]
        private float leapSeconds = 0.18f;

        [SerializeField]
        private float hangSeconds = 0.32f;

        [SerializeField]
        private float plungeHeight = 8f;

        [SerializeField]
        private float plungeSpeed = 36f;

        [SerializeField]
        private float impactRadius = 2.8f;

        [SerializeField]
        private float knockDistance = 3.2f;

        [SerializeField]
        private float damage = 55f;

        private Step step;
        private float timer;
        private Vector3 mark;
        private Vector3 returnPoint;
        private AbilityContext context;
        private Action applyEffects;
        private Action onComplete;
        private GameObject marker;
        private CharacterMovementController movement;

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.context = context;
            this.applyEffects = applyEffects;
            this.onComplete = onComplete;
            var owner = context?.Owner;
            if (owner == null)
            {
                onComplete?.Invoke();
                return;
            }

            this.movement = owner.GetComponent<CharacterMovementController>()
                ?? owner.GetComponentInParent<CharacterMovementController>();
            this.returnPoint = owner.transform.position;
            this.mark = PrototypeAbilityWorld.GroundMarkAhead(owner, this.markDistance);
            this.marker = PrototypeAbilityWorld.MakeMarker(
                "PROTOTYPE Skyfall Mark",
                this.mark + Vector3.up * 0.05f,
                new Vector3(this.impactRadius * 2f, 0.08f, 1.2f),
                new Color(1f, 0.55f, 0.15f, 0.9f));
            this.step = Step.Leap;
            this.timer = this.leapSeconds;
            PrototypeAbilityRuntime.GrantInvulnerability(owner);
            PrototypeAbilityRuntime.LockMotor(owner, Vector3.zero);
            PrototypeAbilityRuntime.SetPlayerHidden(owner, true);
            PrototypeAbilityRuntime.SetPhase("skyfall-leap", $"mark x={this.mark.x:0.00}");
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
            if (this.step == Step.Idle)
            {
                return;
            }

            this.context = context ?? this.context;
            this.applyEffects = applyEffects ?? this.applyEffects;
            this.onComplete = onComplete ?? this.onComplete;
            var owner = this.context?.Owner;
            if (owner == null)
            {
                this.Finish();
                return;
            }

            var dt = Mathf.Max(0f, deltaTime);
            this.timer -= dt;
            switch (this.step)
            {
                case Step.Leap:
                    if (this.timer <= 0f)
                    {
                        this.step = Step.Hang;
                        this.timer = this.hangSeconds;
                        PrototypeAbilityRuntime.SetPhase("skyfall-hang", "off-screen");
                    }

                    break;

                case Step.Hang:
                    if (this.timer <= 0f)
                    {
                        var apex = this.mark + Vector3.up * this.plungeHeight;
                        this.movement?.QueueTeleport(apex);
                        PrototypeAbilityRuntime.SetPlayerHidden(owner, false);
                        PrototypeAbilityRuntime.LockMotor(owner, Vector3.zero);
                        this.step = Step.Plunge;
                        PrototypeAbilityRuntime.SetPhase("skyfall-plunge", $"y={apex.y:0.00}");
                    }

                    break;

                case Step.Plunge:
                    var next = owner.transform.position + Vector3.down * this.plungeSpeed * dt;
                    if (next.y <= this.mark.y)
                    {
                        next.y = this.mark.y;
                        next.x = this.mark.x;
                        this.movement?.QueueTeleport(next);
                        this.Impact(owner);
                        this.Finish();
                        return;
                    }

                    this.movement?.QueueTeleport(new Vector3(this.mark.x, next.y, owner.transform.position.z));
                    PrototypeAbilityRuntime.LockMotor(owner, Vector3.zero);
                    PrototypeAbilityRuntime.SetPhase("skyfall-plunge", $"y={next.y:0.00}");
                    break;
            }
        }

        public void Stop(AbilityContext context)
        {
            this.Finish();
        }

        private void Impact(GameObject owner)
        {
            var self = PrototypeAbilityWorld.FindPlayerHealth(owner);
            var enemies = PrototypeAbilityWorld.FindEnemies(owner);
            var hits = 0;
            for (var i = 0; i < enemies.Count; i++)
            {
                var component = enemies[i] as Component;
                if (component == null || enemies[i].Health == null)
                {
                    continue;
                }

                var delta = component.transform.position - this.mark;
                delta.z = 0f;
                if (delta.magnitude > this.impactRadius)
                {
                    continue;
                }

                enemies[i].Health.TakeDamage(this.context?.Caster, this.damage, null);
                PrototypeEnemyLock.KnockAway(enemies[i], this.mark, this.knockDistance);
                hits++;
            }

            PrototypeAbilityRuntime.SetPhase("skyfall-impact", $"hits={hits} self={(self != null)}");
            this.applyEffects?.Invoke();
        }

        private void Finish()
        {
            var owner = this.context?.Owner;
            if (owner != null)
            {
                PrototypeAbilityRuntime.SetPlayerHidden(owner, false);
                PrototypeAbilityRuntime.UnlockMotor(owner);
                PrototypeAbilityRuntime.ReleaseInvulnerability();
            }

            if (this.marker != null)
            {
                Destroy(this.marker);
                this.marker = null;
            }

            this.step = Step.Idle;
            var complete = this.onComplete;
            this.context = null;
            this.applyEffects = null;
            this.onComplete = null;
            complete?.Invoke();
        }
    }
}

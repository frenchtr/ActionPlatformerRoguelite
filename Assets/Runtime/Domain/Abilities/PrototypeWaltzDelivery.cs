using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// PROTOTYPE Flickering Waltz: i-frames, 10 blink-strikes split across on-screen
    /// enemies. Each blink lands on the far side of the next nearest enemy in the
    /// hit chain. A kill grants a charge.
    /// </summary>
    public sealed class PrototypeWaltzDelivery : MonoBehaviour, IAbilityDelivery
    {
        [SerializeField]
        private int totalStrikes = 10;

        [SerializeField]
        [Tooltip("Pause after each blink so the strikes read as separate hits.")]
        private float strikeInterval = 0.15f;

        [SerializeField]
        private float sideOffset = 1.2f;

        [SerializeField]
        private float damage = 18f;

        private readonly List<IHasHealth> enemies = new();
        private bool active;
        private int strikesDone;
        private int cursor;
        private float timer;
        private Vector3 startPosition;
        private AbilityContext context;
        private Action onComplete;
        private CharacterMovementController movement;
        private ChargeCost charges;

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.context = context;
            this.onComplete = onComplete;
            var owner = context?.Owner;
            this.enemies.Clear();
            if (owner != null)
            {
                this.enemies.AddRange(PrototypeAbilityWorld.FindOnScreenEnemies(owner));
                this.SortHitChain(owner.transform.position);
            }

            if (owner == null || this.enemies.Count == 0)
            {
                PrototypeAbilityRuntime.SetPhase("waltz-miss", "no on-screen enemies");
                onComplete?.Invoke();
                return;
            }

            this.movement = owner.GetComponent<CharacterMovementController>()
                ?? owner.GetComponentInParent<CharacterMovementController>();
            this.charges = this.GetComponent<ChargeCost>();
            this.startPosition = owner.transform.position;
            this.startPosition.z = owner.transform.position.z;
            this.active = true;
            this.strikesDone = 0;
            this.cursor = 0;
            this.timer = 0f;
            PrototypeAbilityRuntime.GrantInvulnerability(owner);
            PrototypeAbilityRuntime.LockMotor(owner, Vector3.zero);
            PrototypeAbilityRuntime.SetPhase("waltz", $"targets={this.enemies.Count}");
            this.Strike(owner);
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
            if (owner == null)
            {
                this.Finish();
                return;
            }

            this.timer -= Mathf.Max(0f, deltaTime);
            if (this.timer > 0f)
            {
                return;
            }

            if (this.strikesDone >= this.totalStrikes || !this.HasLivingTarget())
            {
                PrototypeAbilityRuntime.SetPhase(
                    "waltz",
                    $"strike {this.strikesDone}/{this.totalStrikes} done");
                this.Finish();
                return;
            }

            this.Strike(owner);
        }

        public void Stop(AbilityContext context)
        {
            this.Finish();
        }

        private void Strike(GameObject owner)
        {
            var target = this.NextLiving();
            if (target == null)
            {
                this.Finish();
                return;
            }

            var body = target as Component;
            var farSide = this.FarSideSign(owner.transform.position, body.transform.position);
            var dest = body.transform.position + new Vector3(farSide * this.sideOffset, 0f, 0f);
            dest.y = owner.transform.position.y;
            dest.z = this.startPosition.z;
            this.movement?.Motor?.SetPosition(dest);
            this.movement?.QueueTeleport(dest);
            this.movement?.SetFacingSign(farSide > 0 ? -1 : 1);

            var wasDead = PrototypeAbilityWorld.IsDead(target);
            target.Health?.TakeDamage(this.context?.Caster, this.damage, null);
            var killed = !wasDead && PrototypeAbilityWorld.IsDead(target);
            if (killed)
            {
                this.charges?.Grant(1);
            }

            this.strikesDone++;
            this.timer = Mathf.Max(0.05f, this.strikeInterval);
            PrototypeAbilityRuntime.SetPhase(
                "waltz",
                $"strike {this.strikesDone}/{this.totalStrikes} far={(farSide > 0 ? "R" : "L")} wait={this.timer:0.00}s kill={killed} charges={this.charges?.Charges}");
        }

        private void SortHitChain(Vector3 origin)
        {
            this.enemies.Sort((left, right) =>
            {
                var leftBody = left as Component;
                var rightBody = right as Component;
                var leftDistance = leftBody != null
                    ? Mathf.Abs(leftBody.transform.position.x - origin.x)
                    : float.MaxValue;
                var rightDistance = rightBody != null
                    ? Mathf.Abs(rightBody.transform.position.x - origin.x)
                    : float.MaxValue;
                return leftDistance.CompareTo(rightDistance);
            });
        }

        private int FarSideSign(Vector3 player, Vector3 enemy)
        {
            var delta = enemy.x - player.x;
            if (Mathf.Abs(delta) < 0.05f)
            {
                return PrototypeAbilityWorld.FacingSign(this.context?.Owner);
            }

            return delta > 0f ? 1 : -1;
        }

        private IHasHealth NextLiving()
        {
            if (this.enemies.Count == 0)
            {
                return null;
            }

            for (var i = 0; i < this.enemies.Count; i++)
            {
                var index = (this.cursor + i) % this.enemies.Count;
                var candidate = this.enemies[index];
                if (!PrototypeAbilityWorld.IsDead(candidate))
                {
                    this.cursor = (index + 1) % this.enemies.Count;
                    return candidate;
                }
            }

            return null;
        }

        private bool HasLivingTarget()
        {
            for (var i = 0; i < this.enemies.Count; i++)
            {
                if (!PrototypeAbilityWorld.IsDead(this.enemies[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private void Finish()
        {
            var owner = this.context?.Owner;
            if (owner != null)
            {
                this.movement?.Motor?.SetPosition(this.startPosition);
                this.movement?.QueueTeleport(this.startPosition);
                PrototypeAbilityRuntime.UnlockMotor(owner);
                PrototypeAbilityRuntime.ReleaseInvulnerability();
            }

            this.active = false;
            this.enemies.Clear();
            var complete = this.onComplete;
            this.context = null;
            this.onComplete = null;
            complete?.Invoke();
        }
    }
}

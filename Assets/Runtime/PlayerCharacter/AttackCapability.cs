using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Always-on attack capability. Intentionally not blocked by Dash so Dash+Attack
    /// (dash-strike) can share this path as the combat kit grows.
    /// </summary>
    public sealed class AttackCapability : ICharacterCapability
    {
        private static readonly Collider[] HitBuffer = new Collider[16];

        private readonly AttackModule module;
        private readonly Transform transform;
        private readonly IHasHealth selfHealth;

        private float cooldownRemaining;

        public AttackCapability(AttackModule module, Transform transform, IHasHealth selfHealth)
        {
            this.module = module;
            this.transform = transform;
            this.selfHealth = selfHealth;
        }

        public bool IsAttacking { get; private set; }

        public void Tick(CharacterSimulationContext context, ref Vector3 velocity)
        {
            if (this.cooldownRemaining > 0f)
            {
                this.cooldownRemaining = Mathf.Max(0f, this.cooldownRemaining - context.DeltaTime);
            }

            this.IsAttacking = false;

            if (!context.Command.AttackDown || this.cooldownRemaining > 0f)
            {
                return;
            }

            this.PerformAttack(context);
            this.cooldownRemaining = this.module.Cooldown;
            this.IsAttacking = true;
            this.module.NotifyAttacking(true);
        }

        private void PerformAttack(CharacterSimulationContext context)
        {
            var facing = context.FacingSign < 0 ? -1f : 1f;
            var center = this.transform.position
                + (Vector3.up * this.module.HitboxHeightOffset)
                + (Vector3.right * facing * this.module.HitboxForwardOffset);
            var halfExtents = this.module.HitboxSize * 0.5f;
            var hitCount = Physics.OverlapBoxNonAlloc(
                center,
                halfExtents,
                HitBuffer,
                Quaternion.identity,
                this.module.HitMask,
                QueryTriggerInteraction.Ignore);

            for (var i = 0; i < hitCount; i++)
            {
                var hit = HitBuffer[i];
                if (hit == null)
                {
                    continue;
                }

                var target = hit.GetComponentInParent<IHasHealth>();
                if (target == null || ReferenceEquals(target, this.selfHealth))
                {
                    continue;
                }

                target.Health.TakeDamage(this.module, this.module.Damage, null);
            }
        }
    }
}

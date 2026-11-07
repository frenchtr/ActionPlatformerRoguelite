using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class AttackModule : CharacterModule, IDamageSource
    {
        private static readonly Collider[] HitBuffer = new Collider[16];

        [SerializeField]
        private float damage = 20f;

        [SerializeField]
        private float cooldown = 0.35f;

        [SerializeField]
        private Vector3 hitboxSize = new(1.2f, 1.4f, 1f);

        [SerializeField]
        private float hitboxForwardOffset = 0.9f;

        [SerializeField]
        private float hitboxHeightOffset = 1f;

        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        private bool drawHitboxGizmo = true;

        public override int Priority => 30;

        public bool IsAttacking { get; private set; }

        private float cooldownRemaining;
        private IHasHealth selfHealth;

        private void Awake()
        {
            this.selfHealth = this.GetComponent<IHasHealth>();
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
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
            this.cooldownRemaining = this.cooldown;
            this.IsAttacking = true;
        }

        private void PerformAttack(CharacterSimulationContext context)
        {
            var facing = context.FacingSign < 0 ? -1f : 1f;
            var center = this.transform.position
                + (Vector3.up * this.hitboxHeightOffset)
                + (Vector3.right * facing * this.hitboxForwardOffset);
            var halfExtents = this.hitboxSize * 0.5f;
            var hitCount = Physics.OverlapBoxNonAlloc(
                center,
                halfExtents,
                HitBuffer,
                Quaternion.identity,
                this.hitMask,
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

                target.Health.TakeDamage(this, this.damage, null);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!this.drawHitboxGizmo)
            {
                return;
            }

            var facing = 1f;
            foreach (Transform child in this.transform)
            {
                if (child.name != "GFX")
                {
                    continue;
                }

                facing = child.localScale.x < 0f ? -1f : 1f;
                break;
            }

            var center = this.transform.position
                + (Vector3.up * this.hitboxHeightOffset)
                + (Vector3.right * facing * this.hitboxForwardOffset);

            Gizmos.color = new Color(1f, 0.35f, 0.15f, 0.35f);
            Gizmos.DrawCube(center, this.hitboxSize);
            Gizmos.color = new Color(1f, 0.35f, 0.15f, 0.9f);
            Gizmos.DrawWireCube(center, this.hitboxSize);
        }
    }
}

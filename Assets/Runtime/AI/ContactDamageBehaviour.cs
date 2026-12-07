using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Deals contact damage while overlapping non-ally targets, gated by a per-target cooldown.
    /// Unified across Boss, Elite, and Horde enemies.
    /// </summary>
    public sealed class ContactDamageBehaviour : MonoBehaviour, IDamageSource
    {
        private static readonly Collider[] HitBuffer = new Collider[16];

        [SerializeField]
        private float damage = 5f;

        [SerializeField]
        private float cooldown = 0.75f;

        [SerializeField]
        private Vector3 hitboxSize = new(1.2f, 2f, 1f);

        [SerializeField]
        private Vector3 hitboxOffset = new(0f, 1f, 0f);

        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        private bool ignoreAllies = true;

        private readonly ContactDamageCooldown cooldowns = new();

        public float Damage
        {
            get => this.damage;
            set => this.damage = Mathf.Max(0f, value);
        }

        private void Update()
        {
            this.cooldowns.Tick(Time.deltaTime);
            if (this.damage <= 0f)
            {
                return;
            }

            this.ApplyHits();
        }

        private void ApplyHits()
        {
            var center = this.transform.TransformPoint(this.hitboxOffset);
            var halfExtents = this.hitboxSize * 0.5f;
            var count = Physics.OverlapBoxNonAlloc(
                center,
                halfExtents,
                HitBuffer,
                Quaternion.identity,
                this.hitMask,
                QueryTriggerInteraction.Ignore);

            for (var i = 0; i < count; i++)
            {
                var col = HitBuffer[i];
                if (col == null || col.transform.root == this.transform.root)
                {
                    continue;
                }

                if (this.ignoreAllies && col.GetComponentInParent<EnemyDeath>() != null)
                {
                    continue;
                }

                var hasHealth = col.GetComponentInParent<IHasHealth>();
                if (hasHealth?.Health == null || hasHealth.Health.Current.Value <= 0f)
                {
                    continue;
                }

                if (hasHealth is not Object unityObject)
                {
                    continue;
                }

                var id = unityObject.GetEntityId();
                if (!this.cooldowns.CanHit(id))
                {
                    continue;
                }

                this.cooldowns.MarkHit(id, this.cooldown);
                hasHealth.Health.TakeDamage(this, this.damage * EncounterDamageScale.Of(this), null);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.25f);
            Gizmos.DrawWireCube(this.transform.TransformPoint(this.hitboxOffset), this.hitboxSize);
        }
    }
}

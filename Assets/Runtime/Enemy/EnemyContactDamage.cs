using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy
{
    /// <summary>
    /// Deals damage while overlapping a target, gated by a per-target cooldown.
    /// </summary>
    public class EnemyContactDamage : MonoBehaviour, IDamageSource
    {
        private static readonly Collider[] HitBuffer = new Collider[16];

        [SerializeField]
        private float damage = 5f;

        [SerializeField]
        private float cooldown = 0.5f;

        [SerializeField]
        private Vector3 hitboxSize = new(2.2f, 2f, 1.2f);

        [SerializeField]
        private Vector3 hitboxLocalOffset = new(0f, 1f, 0f);

        [SerializeField]
        private LayerMask hitMask = ~0;

        private readonly ContactDamageCooldown cooldowns = new();

        private void Update()
        {
            this.cooldowns.Tick(Time.deltaTime);
            this.ApplyHits();
        }

        private void ApplyHits()
        {
            var center = this.transform.TransformPoint(this.hitboxLocalOffset);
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

                var hasHealth = col.GetComponentInParent<IHasHealth>();
                if (hasHealth?.Health == null || hasHealth.Health.Current.Value <= 0f)
                {
                    continue;
                }

                // Chaff should threaten the player, not friendly-fire other enemies.
                if (col.GetComponentInParent<EnemyDeath>() != null)
                {
                    continue;
                }

                if (hasHealth is not UnityEngine.Object unityObject)
                {
                    continue;
                }

                var id = unityObject.GetEntityId();
                if (!this.cooldowns.CanHit(id))
                {
                    continue;
                }

                this.cooldowns.MarkHit(id, this.cooldown);
                hasHealth.Health.TakeDamage(this, this.damage, null);
                Debug.Log(
                    $"[EnemyContactDamage] {this.name} hit {col.name} for {this.damage}",
                    this);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.25f);
            Gizmos.DrawWireCube(this.transform.TransformPoint(this.hitboxLocalOffset), this.hitboxSize);
        }
    }
}

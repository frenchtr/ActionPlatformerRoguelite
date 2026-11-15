using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Light body overlap damage so standing inside the boss still hurts.
    /// </summary>
    public sealed class BossContactDamage : MonoBehaviour, IDamageSource
    {
        private static readonly Collider[] HitBuffer = new Collider[8];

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
        private HealthBehaviour selfHealth;

        private readonly Dictionary<int, float> cooldownByTarget = new();

        private void Awake()
        {
            if (this.selfHealth == null)
            {
                this.selfHealth = this.GetComponent<HealthBehaviour>();
            }
        }

        private void Update()
        {
            if (this.damage <= 0f)
            {
                return;
            }

            var keys = new List<int>(this.cooldownByTarget.Keys);
            for (var i = 0; i < keys.Count; i++)
            {
                var key = keys[i];
                var remaining = this.cooldownByTarget[key] - Time.deltaTime;
                if (remaining <= 0f)
                {
                    this.cooldownByTarget.Remove(key);
                }
                else
                {
                    this.cooldownByTarget[key] = remaining;
                }
            }

            var center = this.transform.position + this.hitboxOffset;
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

                var id = target.GetHashCode();
                if (this.cooldownByTarget.ContainsKey(id))
                {
                    continue;
                }

                target.Health.TakeDamage(this, this.damage, null);
                this.cooldownByTarget[id] = this.cooldown;
            }
        }
    }
}

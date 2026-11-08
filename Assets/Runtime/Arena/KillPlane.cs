using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Arena
{
    /// <summary>
    /// Volume that instantly kills any <see cref="HealthBehaviour"/> inside it
    /// (player or enemies that leave the arena). Uses overlap queries so it still
    /// works if a body has no Rigidbody; prefer kinematic Rigidbody on movers so
    /// normal triggers work project-wide.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class KillPlane : MonoBehaviour, IDamageSource
    {
        private static readonly Collider[] OverlapBuffer = new Collider[32];

        [SerializeField]
        private BoxCollider box;

        private void Reset()
        {
            this.box = this.GetComponent<BoxCollider>();
            this.box.isTrigger = true;
        }

        private void Awake()
        {
            if (this.box == null)
            {
                this.box = this.GetComponent<BoxCollider>();
            }

            this.box.isTrigger = true;
        }

        private void FixedUpdate()
        {
            if (this.box == null)
            {
                return;
            }

            var worldCenter = this.transform.TransformPoint(this.box.center);
            var halfExtents = Vector3.Scale(this.box.size * 0.5f, this.transform.lossyScale);
            var count = Physics.OverlapBoxNonAlloc(
                worldCenter,
                halfExtents,
                OverlapBuffer,
                this.transform.rotation,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (var i = 0; i < count; i++)
            {
                this.TryKill(OverlapBuffer[i]);
                OverlapBuffer[i] = null;
            }
        }

        private void TryKill(Collider other)
        {
            if (other == null)
            {
                return;
            }

            var health = other.GetComponentInParent<HealthBehaviour>();
            if (health == null || health.Health == null || health.Health.IsDead)
            {
                return;
            }

            Debug.Log($"[KillPlane] {this.name} killed {health.name}", this);
            health.Health.TakeDamage(this, health.Health.Current.Value + 1f, null);
        }
    }
}

using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    [RequireComponent(typeof(SphereCollider))]
    public sealed class FireballProjectile : MonoBehaviour
    {
        private Vector3 velocity;
        private float damage;
        private float lifetimeRemaining;
        private IDamageSource source;
        private IDamageType damageType;
        private object caster;
        private bool consumed;

        public void Initialize(in FireballSpawnRequest request)
        {
            this.velocity = request.Direction.normalized * request.Speed;
            this.damage = request.Damage;
            this.lifetimeRemaining = request.Lifetime;
            this.source = request.Source;
            this.damageType = request.DamageType;
            this.caster = request.Caster;
            this.consumed = false;

            var sphere = this.GetComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = Mathf.Max(0.05f, request.Radius);

            if (!this.TryGetComponent<Rigidbody>(out var body))
            {
                body = this.gameObject.AddComponent<Rigidbody>();
            }

            body.isKinematic = true;
            body.useGravity = false;
        }

        private void Update()
        {
            if (this.consumed)
            {
                return;
            }

            this.transform.position += this.velocity * Time.deltaTime;
            this.lifetimeRemaining -= Time.deltaTime;
            if (this.lifetimeRemaining <= 0f)
            {
                this.DestroySelf();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (this.consumed || other == null)
            {
                return;
            }

            if (this.caster is Component casterComponent && other.transform.IsChildOf(casterComponent.transform))
            {
                return;
            }

            var hasHealth = other.GetComponentInParent<IHasHealth>();
            if (hasHealth == null)
            {
                this.DestroySelf();
                return;
            }

            hasHealth.Health.TakeDamage(this.source, this.damage, this.damageType ?? FireDamageType.Instance);
            this.DestroySelf();
        }

        private void DestroySelf()
        {
            this.consumed = true;
            Destroy(this.gameObject);
        }
    }
}

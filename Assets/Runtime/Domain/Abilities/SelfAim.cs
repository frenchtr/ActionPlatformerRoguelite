using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>Aim origin on the owner. No reticle.</summary>
    public sealed class SelfAim : MonoBehaviour, IAbilityAim
    {
        [SerializeField]
        private float heightOffset = 1f;

        [SerializeField]
        private float radius = 2.5f;

        public float HeightOffset
        {
            get => this.heightOffset;
            set => this.heightOffset = value;
        }

        public float Radius
        {
            get => this.radius;
            set => this.radius = Mathf.Max(0f, value);
        }

        public void TickPreview(AbilityContext context, float deltaTime)
        {
            this.Commit(context);
        }

        public void Commit(AbilityContext context)
        {
            if (context?.Owner == null)
            {
                return;
            }

            var origin = context.Owner.transform.position + (Vector3.up * this.heightOffset);
            var radius = this.radius;
            var scaling = AbilityScaling.Find(this);
            if (scaling != null)
            {
                radius = scaling.ResolveRadius(context.Owner, this.radius);
            }

            context.AimData = new AimData
            {
                Origin = origin,
                Direction = context.Owner.transform.forward,
                Radius = radius,
                LockedTarget = null,
            };
        }
    }
}

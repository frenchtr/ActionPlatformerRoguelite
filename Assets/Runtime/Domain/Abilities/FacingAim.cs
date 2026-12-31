using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Commits aim direction from <see cref="IAbilityFacing"/> on the owner.
    /// The sign is sampled at fire and stays on <see cref="AimData"/> for the cast.
    /// </summary>
    public sealed class FacingAim : MonoBehaviour, IAbilityAim
    {
        [SerializeField]
        private float heightOffset = 1f;

        public float HeightOffset
        {
            get => this.heightOffset;
            set => this.heightOffset = value;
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

            var facing = context.Owner.GetComponent<IAbilityFacing>()
                ?? context.Owner.GetComponentInParent<IAbilityFacing>();
            var sign = facing == null || facing.FacingSign >= 0 ? 1 : -1;
            var origin = context.Owner.transform.position + (Vector3.up * this.heightOffset);
            context.AimData = new AimData
            {
                Origin = origin,
                Direction = Vector3.right * sign,
                Radius = 0f,
                LockedTarget = null,
            };
        }
    }
}

using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddWeaponReachEffect",
        menuName = "Action Platformer/Effects/Add Weapon Reach")]
    public sealed class AddWeaponReachEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 0.15f;

        public float Amount => this.amount;

        public override IEffect Create(EffectContext context)
        {
            return new AddWeaponReachEffect(context, this.amount);
        }
    }
}

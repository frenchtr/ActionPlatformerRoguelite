using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddWeaponHitboxSizeEffect",
        menuName = "Action Platformer/Effects/Add Weapon Hitbox Size")]
    public sealed class AddWeaponHitboxSizeEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 0.1f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new AddWeaponHitboxSizeEffect(situation, this.amount);
        }
    }
}

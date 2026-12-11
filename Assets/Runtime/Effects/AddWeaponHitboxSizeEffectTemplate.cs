using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "AddWeaponHitboxSizeEffect",
        menuName = "Action Platformer/Effects/Add Weapon Hitbox Size")]
    public sealed class AddWeaponHitboxSizeEffectTemplate : EffectTemplate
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

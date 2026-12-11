using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "RestoreManaEffect",
        menuName = "Action Platformer/Effects/Restore Mana")]
    public sealed class RestoreManaEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float amount = 25f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new RestoreManaEffect(situation, this.amount);
        }
    }
}

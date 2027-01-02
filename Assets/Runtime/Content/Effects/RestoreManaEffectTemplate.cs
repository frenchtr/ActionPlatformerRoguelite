using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "RestoreManaEffect",
        menuName = "Action Platformer/Effects/Restore Mana")]
    public sealed class RestoreManaEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 25f;

        public float Amount => this.amount;

        public override IEffect Create(EffectContext context)
        {
            return new RestoreManaEffect(context, this.amount);
        }
    }
}

using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "HealEffect",
        menuName = "Action Platformer/Effects/Heal")]
    public sealed class HealEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 25f;

        public float Amount => this.amount;

        public override IEffect Create(EffectContext context)
        {
            return new HealEffect(context, this.amount);
        }
    }
}

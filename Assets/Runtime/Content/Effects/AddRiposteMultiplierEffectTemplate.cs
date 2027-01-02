using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddRiposteMultiplierEffect",
        menuName = "Action Platformer/Effects/Add Riposte Multiplier")]
    public sealed class AddRiposteMultiplierEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 0.25f;

        public float Amount => this.amount;

        public override IEffect Create(EffectContext context)
        {
            return new AddRiposteMultiplierEffect(context, this.amount);
        }
    }
}

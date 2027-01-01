using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddManaStrikeCostEffect",
        menuName = "Action Platformer/Effects/Add Mana Strike Cost")]
    public sealed class AddManaStrikeCostEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 2f;

        public float Amount => this.amount;

        public override IEffect Create(EffectPayload payload)
        {
            return new AddManaStrikeCostEffect(payload, this.amount);
        }
    }
}

using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddParryRangeEffect",
        menuName = "Action Platformer/Effects/Add Parry Range")]
    public sealed class AddParryRangeEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 0.5f;

        public float Amount => this.amount;

        public override IEffect Create(EffectPayload payload)
        {
            return new AddParryRangeEffect(payload, this.amount);
        }
    }
}

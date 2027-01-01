using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddBoonMagnitudeEffect",
        menuName = "Action Platformer/Effects/Add Boon Magnitude")]
    public sealed class AddBoonMagnitudeEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private string key;

        [SerializeField]
        private float amount = 1f;

        public string Key => this.key;

        public float Amount => this.amount;

        public override IEffect Create(EffectPayload payload)
        {
            return new AddBoonMagnitudeEffect(payload, this.key, this.amount);
        }
    }
}

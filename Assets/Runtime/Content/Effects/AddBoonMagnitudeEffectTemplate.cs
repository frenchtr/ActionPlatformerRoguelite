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

        public override IEffect Create(EffectSituation situation)
        {
            return new AddBoonMagnitudeEffect(situation, this.key, this.amount);
        }
    }
}

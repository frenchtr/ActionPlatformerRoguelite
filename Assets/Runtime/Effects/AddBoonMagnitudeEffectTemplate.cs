using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "AddBoonMagnitudeEffect",
        menuName = "Action Platformer/Effects/Add Boon Magnitude")]
    public sealed class AddBoonMagnitudeEffectTemplate : EffectTemplate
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

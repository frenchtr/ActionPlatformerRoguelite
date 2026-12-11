using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "AddDashContactDamageEffect",
        menuName = "Action Platformer/Effects/Add Dash Contact Damage")]
    public sealed class AddDashContactDamageEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float amount = 8f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new AddDashContactDamageEffect(situation, this.amount);
        }
    }
}

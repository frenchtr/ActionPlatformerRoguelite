using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddDashContactDamageEffect",
        menuName = "Action Platformer/Effects/Add Dash Contact Damage")]
    public sealed class AddDashContactDamageEffectTemplate : ContentEffectTemplate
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

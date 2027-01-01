using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "EnableDashContactDamageEffect",
        menuName = "Action Platformer/Effects/Enable Dash Contact Damage")]
    public sealed class EnableDashContactDamageEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float damage = 10f;

        public float Damage => this.damage;

        public override IEffect Create(EffectPayload payload)
        {
            return new EnableDashContactDamageEffect(payload, this.damage);
        }
    }
}

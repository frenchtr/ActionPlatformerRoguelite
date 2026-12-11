using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "EnableDashContactDamageEffect",
        menuName = "Action Platformer/Effects/Enable Dash Contact Damage")]
    public sealed class EnableDashContactDamageEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float damage = 10f;

        public float Damage => this.damage;

        public override IEffect Create(EffectSituation situation)
        {
            return new EnableDashContactDamageEffect(situation, this.damage);
        }
    }
}

using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "HealEffect",
        menuName = "Action Platformer/Effects/Heal")]
    public sealed class HealEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float amount = 25f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new HealEffect(situation, this.amount);
        }
    }
}

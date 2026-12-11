using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "AddArrowLifetimeEffect",
        menuName = "Action Platformer/Effects/Add Arrow Lifetime")]
    public sealed class AddArrowLifetimeEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float amount = 0.1f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new AddArrowLifetimeEffect(situation, this.amount);
        }
    }
}

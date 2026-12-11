using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "ReduceBackstepCooldownEffect",
        menuName = "Action Platformer/Effects/Reduce Backstep Cooldown")]
    public sealed class ReduceBackstepCooldownEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float amount = 0.05f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new ReduceBackstepCooldownEffect(situation, this.amount);
        }
    }
}

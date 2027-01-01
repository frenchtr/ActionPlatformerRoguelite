using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "ReduceAbilityCooldownEffect",
        menuName = "Action Platformer/Effects/Reduce Ability Cooldown")]
    public sealed class ReduceAbilityCooldownEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 0.5f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new ReduceAbilityCooldownEffect(situation, this.amount);
        }
    }
}

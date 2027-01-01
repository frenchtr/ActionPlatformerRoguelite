using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "RemoveStatModifiersEffect",
        menuName = "Action Platformer/Effects/Remove Stat Modifiers")]
    public sealed class RemoveStatModifiersEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private EffectStatTarget statTarget = EffectStatTarget.MoveSpeed;

        public EffectStatTarget StatTarget => this.statTarget;

        public override IEffect Create(EffectSituation situation)
        {
            return new RemoveStatModifiersEffect(situation, this.statTarget);
        }
    }
}

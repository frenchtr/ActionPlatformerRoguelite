using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddDefenseWindowGraceEffect",
        menuName = "Action Platformer/Effects/Add Defense Window Grace")]
    public sealed class AddDefenseWindowGraceEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 0.04f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new AddDefenseWindowGraceEffect(situation, this.amount);
        }
    }
}

using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "AddDefenseWindowGraceEffect",
        menuName = "Action Platformer/Effects/Add Defense Window Grace")]
    public sealed class AddDefenseWindowGraceEffectTemplate : EffectTemplate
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

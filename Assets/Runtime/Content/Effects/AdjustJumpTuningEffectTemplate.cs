using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AdjustJumpTuningEffect",
        menuName = "Action Platformer/Effects/Adjust Jump Tuning")]
    public sealed class AdjustJumpTuningEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private JumpTuningField field = JumpTuningField.JumpSpeed;

        [SerializeField]
        private float amount = 1f;

        public JumpTuningField Field => this.field;

        public float Amount => this.amount;

        public override IEffect Create(EffectPayload payload)
        {
            return new AdjustJumpTuningEffect(payload, this.field, this.amount);
        }
    }
}

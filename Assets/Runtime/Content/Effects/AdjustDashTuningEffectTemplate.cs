using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AdjustDashTuningEffect",
        menuName = "Action Platformer/Effects/Adjust Dash Tuning")]
    public sealed class AdjustDashTuningEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private DashTuningField field = DashTuningField.Speed;

        [SerializeField]
        private float amount = 1f;

        public DashTuningField Field => this.field;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new AdjustDashTuningEffect(situation, this.field, this.amount);
        }
    }
}

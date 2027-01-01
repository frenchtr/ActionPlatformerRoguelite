using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddAttackActiveDurationEffect",
        menuName = "Action Platformer/Effects/Add Attack Active Duration")]
    public sealed class AddAttackActiveDurationEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 0.02f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new AddAttackActiveDurationEffect(situation, this.amount);
        }
    }
}

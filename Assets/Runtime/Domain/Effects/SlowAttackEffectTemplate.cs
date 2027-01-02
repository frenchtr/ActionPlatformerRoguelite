using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    [CreateAssetMenu(
        fileName = "SlowAttackEffect",
        menuName = "Action Platformer/Effects/Slow Attack")]
    public sealed class SlowAttackEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float amount;

        /// <summary>
        /// Effect Magnitude for the condition factor. Zero means the slow comes
        /// from Condition Magnitude times the entry ratio.
        /// </summary>
        public float Amount => this.amount;

        public override IEffect Create(EffectContext context)
        {
            return new SlowAttackEffect(context);
        }
    }
}

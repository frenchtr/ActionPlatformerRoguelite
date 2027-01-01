using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddHealthRegenEffect",
        menuName = "Action Platformer/Effects/Add Health Regen")]
    public sealed class AddHealthRegenEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float healthPerSecond = 1f;

        public float HealthPerSecond => this.healthPerSecond;

        public override IEffect Create(EffectSituation situation)
        {
            return new AddHealthRegenEffect(situation, this.healthPerSecond);
        }
    }
}
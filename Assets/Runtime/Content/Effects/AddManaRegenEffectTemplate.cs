using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddManaRegenEffect",
        menuName = "Action Platformer/Effects/Add Mana Regen")]
    public sealed class AddManaRegenEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float manaPerSecond = 1f;

        public float ManaPerSecond => this.manaPerSecond;

        public override IEffect Create(EffectSituation situation)
        {
            return new AddManaRegenEffect(situation, this.manaPerSecond);
        }
    }
}
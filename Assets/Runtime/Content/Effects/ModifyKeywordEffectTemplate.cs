using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "ModifyKeywordEffect",
        menuName = "Action Platformer/Effects/Modify Keyword")]
    public sealed class ModifyKeywordEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private Keyword keyword;

        [SerializeField]
        private ModifierStackingMode mode = ModifierStackingMode.Additive;

        [SerializeField]
        private float value = 2f;

        [SerializeField]
        private ScriptableModifierGroup modifierGroup;

        [SerializeField]
        private int fallbackGroupPriority;

        public Keyword Keyword => this.keyword;

        public ModifierStackingMode Mode => this.mode;

        public float Value => this.value;

        public override IEffect Create(EffectPayload payload)
        {
            IModifierGroup group = this.modifierGroup != null
                ? this.modifierGroup
                : new PriorityModifierGroup(this.fallbackGroupPriority);

            return new ModifyKeywordEffect(payload, this.keyword, this.mode, this.value, group);
        }
    }
}

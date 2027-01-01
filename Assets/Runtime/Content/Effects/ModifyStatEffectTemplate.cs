using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "ModifyStatEffect",
        menuName = "Action Platformer/Effects/Modify Stat")]
    public sealed class ModifyStatEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private EffectStatTarget statTarget = EffectStatTarget.MoveSpeed;

        [SerializeField]
        private ModifierStackingMode mode = ModifierStackingMode.Additive;

        [SerializeField]
        private float value = 2f;

        [SerializeField]
        private ScriptableModifierGroup modifierGroup;

        [SerializeField]
        private int fallbackGroupPriority;

        public EffectStatTarget StatTarget => this.statTarget;

        public ModifierStackingMode Mode => this.mode;

        public float Value => this.value;

        public override IEffect Create(EffectSituation situation)
        {
            IModifierGroup group = this.modifierGroup != null
                ? this.modifierGroup
                : new PriorityModifierGroup(this.fallbackGroupPriority);

            return new ModifyStatEffect(situation, this.statTarget, this.mode, this.value, group);
        }
    }
}

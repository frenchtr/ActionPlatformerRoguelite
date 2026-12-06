using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions
{
    [CreateAssetMenu(
        fileName = "Condition",
        menuName = "Action Platformer/Conditions/Condition")]
    public sealed class ConditionTemplate : ScriptableObject, IConditionTemplate
    {
        [SerializeField]
        private string id;

        [SerializeField]
        private string displayName;

        [SerializeField]
        private ConditionPolarity polarity = ConditionPolarity.Positive;

        [SerializeField]
        private Sprite icon;

        [SerializeField]
        private float duration = 3f;

        [SerializeField]
        private int maxStacks = 5;

        [SerializeField]
        private ConditionStackRefreshMode stackRefreshMode = ConditionStackRefreshMode.RefreshAll;

        [SerializeField]
        private EffectTemplate[] onAppliedEffects;

        [SerializeField]
        private EffectTemplate[] onTickedEffects;

        [SerializeField]
        private EffectTemplate[] onExpiredEffects;

        [SerializeField]
        private EffectTemplate[] onRemovedEffects;

        public string Id => string.IsNullOrEmpty(this.id) ? this.name : this.id;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public ConditionPolarity Polarity => this.polarity;

        public Sprite Icon => this.icon;

        public float Duration => this.duration;

        public int MaxStacks => Mathf.Max(1, this.maxStacks);

        public ConditionStackRefreshMode StackRefreshMode => this.stackRefreshMode;

        public EffectTemplate[] OnAppliedEffects => this.onAppliedEffects;

        public EffectTemplate[] OnTickedEffects => this.onTickedEffects;

        public EffectTemplate[] OnExpiredEffects => this.onExpiredEffects;

        public EffectTemplate[] OnRemovedEffects => this.onRemovedEffects;

        public ICondition Create(GameObject source, IConditionBank bank)
        {
            return new Condition(this, source, bank);
        }
    }
}

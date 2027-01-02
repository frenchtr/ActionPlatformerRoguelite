using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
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
        private string description;

        [SerializeField]
        private ConditionPolarity polarity = ConditionPolarity.Positive;

        [SerializeField]
        private Sprite icon;

        [SerializeField]
        private bool hidden;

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
        private EffectTemplate[] onDispelledEffects;

        [SerializeField]
        private EffectTemplate[] onRemovedEffects;

        [SerializeField]
        private bool persistsUntilRemoved;

        [SerializeField]
        private ConditionIncomingMitigation incomingMitigation = ConditionIncomingMitigation.None;

        [SerializeField]
        private float tickDamagePerSecond;

        [SerializeField]
        private float tickInterval = 1f;

        [SerializeField]
        private bool appliesChill;

        [SerializeField]
        private float chillScale = 1.4f;

        public string Id => string.IsNullOrEmpty(this.id) ? this.name : this.id;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description ?? string.Empty;

        public ConditionPolarity Polarity => this.polarity;

        public Sprite Icon => this.icon;

        /// <summary>
        /// When true, the condition tracker does not show this condition.
        /// The condition still applies.
        /// </summary>
        public bool Hidden => this.hidden;

        public float Duration => this.duration;

        public int MaxStacks => Mathf.Max(1, this.maxStacks);

        public ConditionStackRefreshMode StackRefreshMode => this.stackRefreshMode;

        public EffectTemplate[] OnAppliedEffects => this.onAppliedEffects;

        public EffectTemplate[] OnTickedEffects => this.onTickedEffects;

        public EffectTemplate[] OnExpiredEffects => this.onExpiredEffects;

        public EffectTemplate[] OnDispelledEffects => this.onDispelledEffects;

        public EffectTemplate[] OnRemovedEffects => this.onRemovedEffects;

        /// <summary>
        /// When true, <see cref="ConditionBank.Tick"/> does not expire this condition.
        /// It leaves only through <see cref="IConditionBank.Dispel"/>, <see cref="IConditionBank.Remove"/>,
        /// or <see cref="IConditionBank.Clear"/>.
        /// </summary>
        public bool PersistsUntilRemoved => this.persistsUntilRemoved;

        public ConditionIncomingMitigation IncomingMitigation => this.incomingMitigation;

        public float TickDamagePerSecond => this.tickDamagePerSecond;

        public float TickInterval => this.tickInterval > 0f ? this.tickInterval : 1f;

        public bool AppliesChill => this.appliesChill;

        public float ChillScale => this.chillScale > 1f ? this.chillScale : 1.4f;

        public ICondition Create(GameObject source, IConditionBank bank)
        {
            return new Condition(this, source, bank);
        }

        /// <summary>
        /// In-memory template for a relic whose asset reference is missing.
        /// Not saved with the project.
        /// </summary>
        public static ConditionTemplate CreateRuntime(
            string id,
            string displayName,
            float duration,
            int maxStacks,
            bool persistsUntilRemoved,
            ConditionIncomingMitigation incomingMitigation,
            float tickDamagePerSecond = 0f,
            float tickInterval = 1f,
            bool appliesChill = false,
            float chillScale = 1.4f,
            bool hidden = false,
            string description = null)
        {
            var template = CreateInstance<ConditionTemplate>();
            template.hideFlags = HideFlags.HideAndDontSave;
            template.id = id;
            template.displayName = displayName;
            template.description = description;
            template.duration = duration;
            template.maxStacks = maxStacks;
            template.persistsUntilRemoved = persistsUntilRemoved;
            template.incomingMitigation = incomingMitigation;
            template.tickDamagePerSecond = tickDamagePerSecond;
            template.tickInterval = tickInterval;
            template.appliesChill = appliesChill;
            template.chillScale = chillScale;
            template.hidden = hidden;
            return template;
        }
    }
}

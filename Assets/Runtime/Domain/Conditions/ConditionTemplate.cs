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
        private string displayName;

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
        private EffectEntry[] onAppliedEntries;

        [SerializeField]
        private EffectEntry[] onTickedEntries;

        [SerializeField]
        private EffectEntry[] onExpiredEntries;

        [SerializeField]
        private EffectEntry[] onDispelledEntries;

        [SerializeField]
        private EffectEntry[] onRemovedEntries;

        [SerializeField]
        private bool persistsUntilRemoved;

        [SerializeField]
        private ConditionIncomingMitigation incomingMitigation = ConditionIncomingMitigation.None;

        [SerializeField]
        private float tickInterval = 1f;

        [SerializeField]
        private bool appliesChill;

        [SerializeField]
        private float chillScale = 1.4f;

        /// <summary>
        /// Asset name. Condition identity is this template asset.
        /// </summary>
        public string Id => this.name;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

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

        public EffectEntry[] OnAppliedEntries => this.onAppliedEntries;

        public EffectEntry[] OnTickedEntries => this.onTickedEntries;

        public EffectEntry[] OnExpiredEntries => this.onExpiredEntries;

        public EffectEntry[] OnDispelledEntries => this.onDispelledEntries;

        public EffectEntry[] OnRemovedEntries => this.onRemovedEntries;

        /// <summary>
        /// When true, <see cref="ConditionBank.Tick"/> does not expire this condition.
        /// It leaves only through <see cref="IConditionBank.Dispel"/>, <see cref="IConditionBank.Remove"/>,
        /// or <see cref="IConditionBank.Clear"/>.
        /// </summary>
        public bool PersistsUntilRemoved => this.persistsUntilRemoved;

        public ConditionIncomingMitigation IncomingMitigation => this.incomingMitigation;

        public float TickInterval => this.tickInterval > 0f ? this.tickInterval : 1f;

        public bool AppliesChill => this.appliesChill;

        public float ChillScale => this.chillScale > 1f ? this.chillScale : 1.4f;

        public ICondition Create(
            object source,
            GameObject originator,
            IConditionBank bank,
            float magnitude)
        {
            return new Condition(this, source, originator, bank, magnitude);
        }

        /// <summary>
        /// In-memory template for a relic whose asset reference is missing.
        /// Not saved with the project.
        /// </summary>
        public static ConditionTemplate CreateRuntime(
            string displayName,
            float duration,
            int maxStacks,
            bool persistsUntilRemoved,
            ConditionIncomingMitigation incomingMitigation,
            float tickInterval = 1f,
            bool appliesChill = false,
            float chillScale = 1.4f,
            bool hidden = false,
            EffectEntry[] onTickedEntries = null)
        {
            var template = CreateInstance<ConditionTemplate>();
            template.hideFlags = HideFlags.HideAndDontSave;
            template.name = displayName;
            template.displayName = displayName;
            template.duration = duration;
            template.maxStacks = maxStacks;
            template.persistsUntilRemoved = persistsUntilRemoved;
            template.incomingMitigation = incomingMitigation;
            template.tickInterval = tickInterval;
            template.appliesChill = appliesChill;
            template.chillScale = chillScale;
            template.hidden = hidden;
            template.onTickedEntries = onTickedEntries;
            return template;
        }

        internal void SetEntries(
            EffectEntry[] onApplied,
            EffectEntry[] onTicked,
            EffectEntry[] onExpired,
            EffectEntry[] onDispelled,
            EffectEntry[] onRemoved)
        {
            this.onAppliedEntries = onApplied;
            this.onTickedEntries = onTicked;
            this.onExpiredEntries = onExpired;
            this.onDispelledEntries = onDispelled;
            this.onRemovedEntries = onRemoved;
        }
    }
}

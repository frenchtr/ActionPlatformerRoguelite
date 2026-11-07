using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats
{
    public sealed class StatModifier
    {
        public StatModifier(
            IModifierGroup group,
            ModifierStackingMode mode,
            float value,
            object source = null)
        {
            this.Group = group ?? throw new ArgumentNullException(nameof(group));
            this.Mode = mode;
            this.Value = value;
            this.Source = source;
        }

        public IModifierGroup Group { get; }

        public ModifierStackingMode Mode { get; }

        public float Value { get; }

        public object Source { get; }
    }
}

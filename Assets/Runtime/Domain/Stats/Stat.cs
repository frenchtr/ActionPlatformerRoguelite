using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Stats
{
    /// <summary>
    /// Runtime value with a base, modifiers, and a cached computed value.
    /// Owned by the feature that uses it (Health, Movement, etc.).
    /// </summary>
    public sealed class Stat : IStat
    {
        private readonly List<StatModifier> modifiers = new();
        private float baseValue;
        private float derivedFlat;

        public event Action Changed;

        public float Base
        {
            get => this.baseValue;
            set
            {
                this.baseValue = value;
                this.Recalculate();
                this.Changed?.Invoke();
            }
        }

        public float Value { get; private set; }

        public IReadOnlyList<StatModifier> Modifiers => this.modifiers;

        /// <summary>
        /// Extra flat applied with <see cref="Base"/> before modifiers.
        /// The player stat graph writes this from Might. It is not a modifier.
        /// </summary>
        internal float DerivedFlat
        {
            get => this.derivedFlat;
            set => this.derivedFlat = value;
        }

        public void AddModifier(StatModifier modifier)
        {
            if (modifier == null)
            {
                throw new ArgumentNullException(nameof(modifier));
            }

            this.modifiers.Add(modifier);
            this.Recalculate();
            this.Changed?.Invoke();
        }

        public bool RemoveModifier(StatModifier modifier)
        {
            if (modifier == null)
            {
                return false;
            }

            if (!this.modifiers.Remove(modifier))
            {
                return false;
            }

            this.Recalculate();
            this.Changed?.Invoke();
            return true;
        }

        public int RemoveModifiersFromSource(object source)
        {
            if (source == null)
            {
                return 0;
            }

            var removed = this.modifiers.RemoveAll(m => ReferenceEquals(m.Source, source));
            if (removed > 0)
            {
                this.Recalculate();
                this.Changed?.Invoke();
            }

            return removed;
        }

        public void ClearModifiers()
        {
            if (this.modifiers.Count == 0)
            {
                return;
            }

            this.modifiers.Clear();
            this.Recalculate();
            this.Changed?.Invoke();
        }

        /// <summary>
        /// Evaluation: start from base; for each group sorted by priority ascending,
        /// apply Additive sum, then PercentAdditive sum as (1 + sum), then each Multiplicative
        /// in insertion order, then the last Override in the group if any.
        /// </summary>
        public void Recalculate()
        {
            this.Value = this.Compute(this.baseValue);
        }

        /// <summary>
        /// Same order as <see cref="Recalculate"/>, starting from
        /// <paramref name="fromBase"/> plus this stat's own <see cref="Base"/>.
        /// Keyword ticks pass the effect's live Bleed value as <paramref name="fromBase"/>.
        /// </summary>
        public float Evaluate(float fromBase)
        {
            return this.Compute(fromBase + this.baseValue);
        }

        private float Compute(float startBase)
        {
            var value = startBase + this.derivedFlat;

            if (this.modifiers.Count > 0)
            {
                var groups = this.BuildOrderedGroups();
                for (var g = 0; g < groups.Count; g++)
                {
                    var groupModifiers = groups[g];
                    var additive = 0f;
                    var percentAdditive = 0f;
                    StatModifier lastOverride = null;

                    for (var i = 0; i < groupModifiers.Count; i++)
                    {
                        var modifier = groupModifiers[i];
                        switch (modifier.Mode)
                        {
                            case ModifierStackingMode.Additive:
                                additive += modifier.Value;
                                break;
                            case ModifierStackingMode.PercentAdditive:
                                percentAdditive += modifier.Value;
                                break;
                            case ModifierStackingMode.Override:
                                lastOverride = modifier;
                                break;
                        }
                    }

                    value += additive;
                    value *= 1f + percentAdditive;

                    for (var i = 0; i < groupModifiers.Count; i++)
                    {
                        var modifier = groupModifiers[i];
                        if (modifier.Mode == ModifierStackingMode.Multiplicative)
                        {
                            value *= modifier.Value;
                        }
                    }

                    if (lastOverride != null)
                    {
                        value = lastOverride.Value;
                    }
                }
            }

            return value;
        }

        private List<List<StatModifier>> BuildOrderedGroups()
        {
            var order = new List<IModifierGroup>();
            var map = new Dictionary<IModifierGroup, List<StatModifier>>();

            for (var i = 0; i < this.modifiers.Count; i++)
            {
                var modifier = this.modifiers[i];
                if (!map.TryGetValue(modifier.Group, out var list))
                {
                    list = new List<StatModifier>();
                    map.Add(modifier.Group, list);
                    order.Add(modifier.Group);
                }

                list.Add(modifier);
            }

            var indexed = new List<(int Priority, int Index, IModifierGroup Group)>(order.Count);
            for (var i = 0; i < order.Count; i++)
            {
                indexed.Add((order[i].Priority, i, order[i]));
            }

            indexed.Sort((a, b) =>
            {
                var byPriority = a.Priority.CompareTo(b.Priority);
                return byPriority != 0 ? byPriority : a.Index.CompareTo(b.Index);
            });

            var result = new List<List<StatModifier>>(indexed.Count);
            for (var i = 0; i < indexed.Count; i++)
            {
                result.Add(map[indexed[i].Group]);
            }

            return result;
        }
    }
}

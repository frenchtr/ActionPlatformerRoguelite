using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Stats
{
    /// <summary>
    /// Read-only window onto a stat owned by the player graph.
    /// </summary>
    public sealed class StatView : IStat
    {
        private readonly IStat inner;

        public StatView(IStat inner)
        {
            this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
        }

        public event Action Changed
        {
            add => this.inner.Changed += value;
            remove => this.inner.Changed -= value;
        }

        public float Base => this.inner.Base;

        public float Value => this.inner.Value;

        public IReadOnlyList<StatModifier> Modifiers => this.inner.Modifiers;

        public void AddModifier(StatModifier modifier)
        {
            throw new InvalidOperationException("Stat views are read-only.");
        }

        public bool RemoveModifier(StatModifier modifier)
        {
            throw new InvalidOperationException("Stat views are read-only.");
        }

        public int RemoveModifiersFromSource(object source)
        {
            throw new InvalidOperationException("Stat views are read-only.");
        }

        public void ClearModifiers()
        {
            throw new InvalidOperationException("Stat views are read-only.");
        }

        public void Recalculate()
        {
            throw new InvalidOperationException("Stat views are read-only.");
        }
    }
}

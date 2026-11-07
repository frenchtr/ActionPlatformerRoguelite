using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats
{
    public interface IStat
    {
        float Base { get; }
        float Value { get; }
        IReadOnlyList<StatModifier> Modifiers { get; }
        
        event Action Changed;
        
        void AddModifier(StatModifier modifier);
        bool RemoveModifier(StatModifier modifier);
        int RemoveModifiersFromSource(object source);
        void ClearModifiers();
        void Recalculate();
    }
}

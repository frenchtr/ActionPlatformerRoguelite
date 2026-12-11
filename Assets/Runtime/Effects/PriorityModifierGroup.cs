using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    /// <summary>
    /// Lightweight <see cref="IModifierGroup"/> when no ScriptableObject group is assigned.
    /// </summary>
    public sealed class PriorityModifierGroup : IModifierGroup
    {
        public PriorityModifierGroup(int priority)
        {
            this.Priority = priority;
        }

        public int Priority { get; }
    }
}

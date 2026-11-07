using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Stats
{
    /// <summary>
    /// Ad-hoc modifier group for inspector debugging. Keyed only by priority.
    /// </summary>
    public sealed class DebugModifierGroup : IModifierGroup
    {
        public int Priority { get; set; }
    }
}

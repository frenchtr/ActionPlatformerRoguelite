namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions
{
    public enum ConditionStackRefreshMode
    {
        /// <summary>Each stack keeps its own timer; new stacks do not refresh older ones.</summary>
        Independent = 0,

        /// <summary>A new apply resets every active stack of this template to full duration.</summary>
        RefreshAll = 1,
    }
}

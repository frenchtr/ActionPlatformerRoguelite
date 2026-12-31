namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation
{
    /// <summary>
    /// How authored from/to values are interpreted relative to the binding rest pose.
    /// </summary>
    public enum ValueMode
    {
        /// <summary>
        /// From/to are absolute local values.
        /// </summary>
        Absolute = 0,

        /// <summary>
        /// From/to are offsets applied to the rest pose.
        /// </summary>
        Relative = 1,
    }
}

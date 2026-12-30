namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation
{
    /// <summary>
    /// How a clip contribution mixes with other contributions for the same property.
    /// </summary>
    public enum BlendMode
    {
        /// <summary>
        /// Absolute property value. Overlapping overrides are weight-averaged.
        /// </summary>
        Override = 0,

        /// <summary>
        /// Offset relative to the rest value, accumulated on top of the override result.
        /// </summary>
        Additive = 1,
    }
}

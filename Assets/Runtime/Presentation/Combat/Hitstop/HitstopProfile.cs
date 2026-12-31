namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.Hitstop
{
    /// <summary>
    /// Significance bucket for hitstop feel. Duration and near-zero depth come from the matching profile.
    /// </summary>
    public enum HitstopProfile
    {
        None = 0,
        /// <summary>Normal enemy hits and other small contacts — almost unnoticeable.</summary>
        Subtle = 1,
        /// <summary>Light-to-medium player hits and elite/boss outgoing strikes.</summary>
        Notable = 2,
        /// <summary>Timed block, parry, and heavy incoming verbs (charge, slam, etc.).</summary>
        Dramatic = 3,
    }
}

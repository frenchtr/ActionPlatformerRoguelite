namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Which Shadowstep verb the current cast runs.
    /// </summary>
    public enum ShadowstepCastStage
    {
        None = 0,
        Cloak = 1,
        Strike = 2,
    }

    /// <summary>
    /// HUD stage ids for a staged ability. Stage 1 is cloak, Stage 2 is strike.
    /// </summary>
    public static class ShadowstepStages
    {
        public const int Cloak = 1;

        public const int Strike = 2;
    }
}

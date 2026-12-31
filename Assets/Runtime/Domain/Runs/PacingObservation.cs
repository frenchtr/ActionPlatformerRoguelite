namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// One pacing sample from the fight around the player. Tension reads the elite flag.
    /// Intensity reads the surround count.
    /// </summary>
    public readonly struct PacingObservation
    {
        public int SurroundingEnemies { get; init; }

        public bool EliteOrBossPresent { get; init; }

        public static PacingObservation FromSample(in IntensityFieldSample sample)
        {
            return new PacingObservation
            {
                SurroundingEnemies = sample.SurroundingEnemies,
                EliteOrBossPresent = sample.EliteOrBossPresent,
            };
        }
    }
}

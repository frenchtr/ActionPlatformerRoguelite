namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Stable ids for authored signature abilities. Empty saves resolve to <see cref="Pulse"/>.
    /// </summary>
    public static class SignatureAbilityIds
    {
        public const string Pulse = "signature-pulse";

        public const string Arc = "arc";

        public const string RollingThunder = "rolling-thunder";

        public const string Skyfall = "skyfall";

        public const string Grapple = "grapple";

        public const string FlickeringWaltz = "flickering-waltz";

        public const string Shadowstep = "shadowstep";

        public const string Smite = SmiteIds.AbilityId;

        public static string Normalize(string abilityId)
        {
            if (string.IsNullOrEmpty(abilityId))
            {
                return Pulse;
            }

            // Earlier builds saved the forward cut under this placeholder id.
            if (abilityId == "draft-burst")
            {
                return Arc;
            }

            return abilityId;
        }
    }
}

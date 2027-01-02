namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Stable ids for authored Abilities. Empty, retired, and placeholder saves resolve to <see cref="Default"/>.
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

        /// <summary>Loadout Ability used when a save id is missing, unknown, or retired.</summary>
        public const string Default = Skyfall;

        public static string Normalize(string abilityId)
        {
            if (string.IsNullOrEmpty(abilityId) || IsRetired(abilityId))
            {
                return Default;
            }

            return abilityId;
        }

        public static bool IsRetired(string abilityId)
        {
            return abilityId == Pulse
                || abilityId == Arc
                || abilityId == "draft-burst";
        }
    }
}

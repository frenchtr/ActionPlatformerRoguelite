namespace TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression
{
    /// <summary>
    /// Bound Homes owner. Loadout, Keepsakes, Home Upgrades, and Unlocks.
    /// </summary>
    public static class HomesAccess
    {
        private static IHomes homes;

        public static IHomes Current => homes;

        public static void Bind(IHomes value)
        {
            homes = value;
        }

        public static void Unbind(IHomes value)
        {
            if (ReferenceEquals(homes, value))
            {
                homes = null;
            }
        }
    }
}

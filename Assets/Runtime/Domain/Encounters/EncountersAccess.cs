namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Bound Encounters owner. Rooms unlock asks Encounters to Arm.
    /// </summary>
    public static class EncountersAccess
    {
        private static IEncounters encounters;

        public static IEncounters Current => encounters;

        public static void Bind(IEncounters value)
        {
            encounters = value;
        }

        public static void Unbind(IEncounters value)
        {
            if (ReferenceEquals(encounters, value))
            {
                encounters = null;
            }
        }
    }
}

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// Enemy health and damage multiplier for endless mode.
    /// Scripted-run spawns stay at 1.
    /// </summary>
    public static class EncounterStatScale
    {
        public static float Multiplier(int encounterRoomsReached, float scalePerRoom)
        {
            if (encounterRoomsReached <= 0 || scalePerRoom <= 0f)
            {
                return 1f;
            }

            return 1f + (scalePerRoom * encounterRoomsReached);
        }

        public static float ForSpawn(bool endlessActive, int encounterRoomsReached, float scalePerRoom)
        {
            if (!endlessActive)
            {
                return 1f;
            }

            return Multiplier(encounterRoomsReached, scalePerRoom);
        }
    }
}

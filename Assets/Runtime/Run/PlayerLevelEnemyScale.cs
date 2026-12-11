using ExperienceModel = TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience.Experience;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Extra enemy health and damage when the player is a higher level than the
    /// combat rooms already cleared usually reach. On pace or behind, this stays at 1
    /// so the depth curve is the floor.
    /// </summary>
    public static class PlayerLevelEnemyScale
    {
        public const float DefaultXpPerCombatRoom = 120f;

        public const float DefaultScalePerSurplusLevel = 0.08f;

        public const float DefaultBaseRequired = 100f;

        public static int ExpectedLevel(int combatRoomsBefore, float xpPerCombatRoom, float baseRequired)
        {
            if (combatRoomsBefore <= 0 || xpPerCombatRoom <= 0f)
            {
                return 1;
            }

            var required = baseRequired > 0f ? baseRequired : DefaultBaseRequired;
            return ExperienceModel.LevelAfterXp(xpPerCombatRoom * combatRoomsBefore, required);
        }

        public static float Multiplier(int playerLevel, int expectedLevel, float scalePerSurplusLevel)
        {
            var surplus = playerLevel - expectedLevel;
            if (surplus <= 0 || scalePerSurplusLevel <= 0f)
            {
                return 1f;
            }

            return 1f + (scalePerSurplusLevel * surplus);
        }

        public static float ForSpawn(
            int playerLevel,
            int combatRoomsBefore,
            float xpPerCombatRoom,
            float baseRequired,
            float scalePerSurplusLevel)
        {
            var expected = ExpectedLevel(combatRoomsBefore, xpPerCombatRoom, baseRequired);
            return Multiplier(playerLevel, expected, scalePerSurplusLevel);
        }
    }
}

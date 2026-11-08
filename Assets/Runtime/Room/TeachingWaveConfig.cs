namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Shared teaching-wave defaults for APR-11 (first combat room).
    /// One small finite wave — not the denser Horde curve from APR-15.
    /// </summary>
    public static class TeachingWaveConfig
    {
        public const string RoomId = "TeachingHorde";

        public const string SceneName = "TeachingHorde";

        public const int EnemyCount = 3;

        public const float DelayBeforeSpawn = 0.5f;

        public static WaveDefinition[] CreateDefaultWaves()
        {
            return new[]
            {
                new WaveDefinition
                {
                    Count = EnemyCount,
                    DelayBeforeSpawn = DelayBeforeSpawn,
                },
            };
        }
    }
}

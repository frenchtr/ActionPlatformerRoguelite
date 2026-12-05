namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    /// <summary>
    /// Canonical clip path families for combat SFX. Player and enemy pools must stay disjoint
    /// (APR-114 / APR-115). <c>AudioCueBinder</c> and EditMode tests share these lists.
    /// </summary>
    public static class CombatSfxPools
    {
        public static readonly string[] PlayerSwing =
        {
            "Assets/Runtime/Audio/Clips/Player/swing_blade_01.ogg",
            "Assets/Runtime/Audio/Clips/Player/swing_cloth_01.ogg",
            "Assets/Runtime/Audio/Clips/Player/swing_cloth_02.ogg",
        };

        public static readonly string[] PlayerDashSwing =
        {
            "Assets/Runtime/Audio/Clips/Player/dash_swing_blade_01.ogg",
            "Assets/Runtime/Audio/Clips/Player/dash_swing_draw_01.ogg",
        };

        public static readonly string[] PlayerDash =
        {
            "Assets/Runtime/Audio/Clips/Player/dash_whoosh_01.ogg",
            "Assets/Runtime/Audio/Clips/Player/dash_whoosh_02.ogg",
        };

        public static readonly string[] PlayerBlock =
        {
            "Assets/Runtime/Audio/Clips/Ui/latch_01.ogg",
            "Assets/Runtime/Audio/Clips/Combat/impact_slam_01.ogg",
        };

        public static readonly string[] PlayerTimedBlock =
        {
            "Assets/Runtime/Audio/Clips/Combat/impact_slash_01.ogg",
            "Assets/Runtime/Audio/Clips/Combat/impact_slash_02.ogg",
        };

        public static readonly string[] PlayerParry =
        {
            "Assets/Runtime/Audio/Clips/Combat/ability_cast_01.ogg",
            "Assets/Runtime/Audio/Clips/Combat/ability_cast_02.ogg",
        };

        public static readonly string[] PlayerRiposte =
        {
            "Assets/Runtime/Audio/Clips/Combat/hit_confirm_02.ogg",
            "Assets/Runtime/Audio/Clips/Combat/hit_confirm_03.ogg",
        };

        public static readonly string[] EnemyMeleeSlash =
        {
            "Assets/Runtime/Audio/Clips/Combat/enemy_slash_01.ogg",
            "Assets/Runtime/Audio/Clips/Combat/enemy_slash_02.ogg",
        };

        public static readonly string[] EnemyTelegraph =
        {
            "Assets/Runtime/Audio/Clips/Combat/enemy_telegraph_01.ogg",
            "Assets/Runtime/Audio/Clips/Combat/enemy_telegraph_02.ogg",
        };

        /// <summary>
        /// Full enemy slash family (active + telegraph). Must not intersect player swing paths.
        /// </summary>
        public static readonly string[] EnemySlashFamily =
        {
            "Assets/Runtime/Audio/Clips/Combat/enemy_slash_01.ogg",
            "Assets/Runtime/Audio/Clips/Combat/enemy_slash_02.ogg",
            "Assets/Runtime/Audio/Clips/Combat/enemy_telegraph_01.ogg",
            "Assets/Runtime/Audio/Clips/Combat/enemy_telegraph_02.ogg",
        };
    }
}

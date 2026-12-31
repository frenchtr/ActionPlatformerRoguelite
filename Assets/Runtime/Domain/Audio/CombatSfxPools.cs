namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Audio
{
    /// <summary>
    /// Canonical clip path families for combat SFX. Player and enemy weapon pools must stay disjoint
    /// (APR-114 / APR-115). Weapon families are the takes inside each Audio Random Container.
    /// <c>AudioCueBinder</c> and EditMode tests share these lists. Player dash is its own
    /// container and is not part of the sword pack. <see cref="BodyHit"/> is shared by
    /// Hit Confirm and Player Hurt.
    /// </summary>
    public static class CombatSfxPools
    {
        public static readonly string[] PlayerSwing =
        {
            "Assets/ThirdParty/Whooshes SFX Pack LITE Edition Unity/Short/Standard/MOVEActv_Short_HA_WHOOSH_01.wav",
            "Assets/ThirdParty/Whooshes SFX Pack LITE Edition Unity/Short/Standard/MOVEActv_Short_HA_WHOOSH_08.wav",
        };

        public static readonly string[] PlayerDashSwing =
        {
            "Assets/ThirdParty/Deadly Kombat Free version/kick_short_whoosh_12.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/kick_short_whoosh_23.wav",
        };

        /// <summary>
        /// Clips inside the Dash Audio Random Container shared by Player Dash and Player Dash Swing.
        /// </summary>
        public static readonly string[] PlayerDash =
        {
            "Assets/ThirdParty/Deadly Kombat Free version/kick_short_whoosh_12.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/kick_short_whoosh_23.wav",
        };

        public static readonly string[] PlayerBlock =
        {
            "Assets/ThirdParty/Deadly Kombat Free version/block_large_59.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/block_large_71.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/block_medium_09.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/block_medium_25.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/block_small_69.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/block_small_73.wav",
        };

        public static readonly string[] PlayerTimedBlock =
        {
            "Assets/ThirdParty/Deadly Kombat Free version/block_large_59.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/block_large_71.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/block_medium_09.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/block_medium_25.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/block_small_69.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/block_small_73.wav",
        };

        public static readonly string[] PlayerParry =
        {
            "Assets/ThirdParty/SwordSoundPack/SWORD_05.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_18.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_24.wav",
        };

        public static readonly string[] PlayerRiposte =
        {
            "Assets/ThirdParty/Deadly Kombat Free version/blade_hit_07.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/blade_hit_08.wav",
        };

        public static readonly string[] EnemyMeleeSlash =
        {
            "Assets/ThirdParty/Deadly Kombat Free version/body_hit_small_11.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/body_hit_small_20.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/body_hit_small_23.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/body_hit_small_79.wav",
        };

        public static readonly string[] EnemyTelegraph =
        {
            "Assets/ThirdParty/Whooshes SFX Pack LITE Edition Unity/Short/Standard/MOVEActv_Short_HA_WHOOSH_01.wav",
            "Assets/ThirdParty/Whooshes SFX Pack LITE Edition Unity/Short/Standard/MOVEActv_Short_HA_WHOOSH_08.wav",
        };

        /// <summary>
        /// Small flesh impacts shared by Hit Confirm (player lands a hit) and Player Hurt
        /// (player takes a hit). Same takes on purpose: both cues are body contact.
        /// </summary>
        public static readonly string[] BodyHit =
        {
            "Assets/ThirdParty/Deadly Kombat Free version/body_hit_small_11.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/body_hit_small_20.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/body_hit_small_23.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/body_hit_small_79.wav",
        };

        /// <summary>
        /// Full enemy slash family (active + telegraph). Must not intersect player swing paths.
        /// </summary>
        public static readonly string[] EnemySlashFamily =
        {
            "Assets/ThirdParty/Deadly Kombat Free version/body_hit_small_11.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/body_hit_small_20.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/body_hit_small_23.wav",
            "Assets/ThirdParty/Deadly Kombat Free version/body_hit_small_79.wav",
        };
    }
}

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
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
            "Assets/ThirdParty/SwordSoundPack/SWORD_05.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_18.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_19.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_24.wav",
        };

        public static readonly string[] PlayerDashSwing =
        {
            "Assets/ThirdParty/SwordSoundPack/SWORD_06.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_10.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_22.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_23.wav",
        };

        /// <summary>
        /// Clip inside the Player Dash Audio Random Container. Pitch and volume scatter live on
        /// that container, so this list is the clip identity for disjointness rather than a take pool.
        /// </summary>
        public static readonly string[] PlayerDash =
        {
            "Assets/ThirdParty/Casual Game Sounds U6/CasualGameSounds/DM-CGS-39.wav",
        };

        public static readonly string[] PlayerBlock =
        {
            "Assets/ThirdParty/SwordSoundPack/SWORD_02.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_13.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_14.wav",
        };

        public static readonly string[] PlayerTimedBlock =
        {
            "Assets/ThirdParty/SwordSoundPack/SWORD_04.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_07.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_25.wav",
        };

        public static readonly string[] PlayerParry =
        {
            "Assets/ThirdParty/SwordSoundPack/SWORD_01.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_03.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_08.wav",
        };

        public static readonly string[] PlayerRiposte =
        {
            "Assets/ThirdParty/SwordSoundPack/SWORD_11.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_26.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_28.wav",
        };

        public static readonly string[] EnemyMeleeSlash =
        {
            "Assets/ThirdParty/SwordSoundPack/SWORD_15.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_16.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_21.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_27.wav",
        };

        public static readonly string[] EnemyTelegraph =
        {
            "Assets/ThirdParty/SwordSoundPack/SWORD_09.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_12.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_17.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_20.wav",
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
            "Assets/ThirdParty/SwordSoundPack/SWORD_15.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_16.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_21.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_27.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_09.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_12.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_17.wav",
            "Assets/ThirdParty/SwordSoundPack/SWORD_20.wav",
        };
    }
}

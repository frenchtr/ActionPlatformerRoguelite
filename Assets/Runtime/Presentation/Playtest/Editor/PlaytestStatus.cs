using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Playtest
{
    /// <summary>
    /// One read of Play Mode, loaded scenes, and the live player. Agents use this
    /// instead of scraping the Hierarchy after every pause.
    /// </summary>
    [Serializable]
    public sealed class PlaytestStatus
    {
        public bool IsPlaying;
        public bool IsPaused;
        public bool IsReady;
        public int FrameCount;
        public float Time;
        public string[] LoadedScenes = Array.Empty<string>();
        public bool GameplayLoaded;
        public bool HubLoaded;
        public bool HasPlayer;
        public string PlayerName;
        public float PlayerX;
        public float PlayerY;
        public float PlayerZ;
        public float VelocityX;
        public float VelocityY;
        public float VelocityZ;
        public int FacingSign = 1;
        public bool Grounded;
        public bool HasHealth;
        public float HealthCurrent;
        public float HealthMaximum;
        public bool HealthDead;
        public bool HasMana;
        public float ManaCurrent;
        public float ManaMaximum;
        public bool HasGold;
        public int Gold;
        public bool HasRoom;
        public string RoomId;
        public string RoomType;
        public int ActiveRoomCount;
        public int EnemyCount;
    }
}

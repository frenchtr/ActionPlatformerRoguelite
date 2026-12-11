using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    /// <summary>
    /// Listening preferences. These are not run or meta-progress save data.
    /// A missing key loads full volume, so a stored 0 stays muted.
    /// </summary>
    public sealed class PlayerAudioSettingsPrefsStore : IPlayerAudioSettingsStore
    {
        public const string MasterKey = "audio.master";

        public const string MusicKey = "audio.music";

        public const string AmbienceKey = "audio.ambience";

        public const string SfxKey = "audio.sfx";

        public PlayerAudioSettings Load()
        {
            return new PlayerAudioSettings(
                Read(MasterKey),
                Read(MusicKey),
                Read(AmbienceKey),
                Read(SfxKey));
        }

        public void Save(PlayerAudioSettings settings)
        {
            if (settings == null)
            {
                return;
            }

            PlayerPrefs.SetFloat(MasterKey, settings.Master);
            PlayerPrefs.SetFloat(MusicKey, settings.Music);
            PlayerPrefs.SetFloat(AmbienceKey, settings.Ambience);
            PlayerPrefs.SetFloat(SfxKey, settings.Sfx);
            PlayerPrefs.Save();
        }

        private static float Read(string key)
        {
            if (!PlayerPrefs.HasKey(key))
            {
                return PlayerAudioSettings.DefaultLevel;
            }

            return PlayerAudioSettings.Clamp(PlayerPrefs.GetFloat(key));
        }
    }
}

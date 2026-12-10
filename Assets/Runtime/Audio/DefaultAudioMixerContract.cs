using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    /// <summary>
    /// Maps <see cref="AudioBus"/> / <see cref="AudioSnapshotId"/> to the group, snapshot,
    /// and exposed-parameter names authored on DefaultAudioMixer.
    /// </summary>
    public static class DefaultAudioMixerContract
    {
        public static string GetOutputGroupName(AudioBus bus)
        {
            return bus switch
            {
                AudioBus.Music => "Music Trim",
                AudioBus.Ambience => "Ambience Trim",
                AudioBus.Stinger => "Stinger Trim",
                AudioBus.Sfx => "SFX Trim",
                AudioBus.SfxImpact => "Impacts",
                AudioBus.SfxWhoosh => "Whooshes",
                AudioBus.SfxFoley => "Foley",
                AudioBus.Ui => "UI Trim",
                _ => throw new ArgumentOutOfRangeException(nameof(bus), bus, "Master is not a playback output."),
            };
        }

        public static string GetVolumeParameterName(AudioBus bus)
        {
            return bus switch
            {
                AudioBus.Master => "MasterVolume",
                AudioBus.Music => "MusicTrim",
                AudioBus.Ambience => "AmbienceTrim",
                AudioBus.Stinger => "StingerTrim",
                AudioBus.Sfx or AudioBus.SfxImpact or AudioBus.SfxWhoosh or AudioBus.SfxFoley => "SFXTrim",
                AudioBus.Ui => "UITrim",
                _ => throw new ArgumentOutOfRangeException(nameof(bus), bus, null),
            };
        }

        public static string GetSnapshotName(AudioSnapshotId snapshot)
        {
            return snapshot switch
            {
                AudioSnapshotId.Gameplay => "Gameplay",
                AudioSnapshotId.Paused => "Paused",
                AudioSnapshotId.Boss => "Boss",
                AudioSnapshotId.RunEnd => "Run End",
                _ => throw new ArgumentOutOfRangeException(nameof(snapshot), snapshot, null),
            };
        }

        public static float GetTransitionSeconds(AudioSnapshotId from, AudioSnapshotId to)
        {
            if (to == AudioSnapshotId.Paused)
            {
                return 0.2f;
            }

            if (to == AudioSnapshotId.Boss)
            {
                return 1.0f;
            }

            if (to == AudioSnapshotId.RunEnd)
            {
                return 0.4f;
            }

            // Returning to Gameplay uses the reverse duration of the state we leave.
            return from switch
            {
                AudioSnapshotId.Paused => 0.35f,
                AudioSnapshotId.Boss => 1.0f,
                AudioSnapshotId.RunEnd => 0.4f,
                _ => 0.35f,
            };
        }
    }
}

using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor
{
    /// <summary>
    /// Reimports hand-dropped CC0 clips and rewrites SoundCue.resource with Editor-correct
    /// fileIDs so playback works in Play Mode.
    /// </summary>
    public static class AudioCueBinder
    {
        private static readonly Dictionary<string, string> CueToClipPath = new()
        {
            ["Player Swing"] = "Assets/Runtime/Audio/Clips/Player/swing_blade_01.ogg",
            ["Player Dash Swing"] = "Assets/Runtime/Audio/Clips/Player/dash_swing_blade_01.ogg",
            ["Player Dash"] = "Assets/Runtime/Audio/Clips/Player/dash_whoosh_01.ogg",
            ["Player Jump"] = "Assets/Runtime/Audio/Clips/Player/jump_01.ogg",
            ["Player Wall Jump"] = "Assets/Runtime/Audio/Clips/Player/wall_jump_01.ogg",
            ["Player Land"] = "Assets/Runtime/Audio/Clips/Player/land_01.ogg",
            ["Footstep"] = "Assets/Runtime/Audio/Clips/Player/footstep_01.ogg",
            ["Hit Confirm"] = "Assets/Runtime/Audio/Clips/Combat/hit_confirm_01.ogg",
            ["Player Hurt"] = "Assets/Runtime/Audio/Clips/Combat/player_hurt_01.ogg",
            ["Player Death"] = "Assets/Runtime/Audio/Clips/Combat/player_death_01.ogg",
            ["Enemy Death"] = "Assets/Runtime/Audio/Clips/Combat/enemy_death_01.ogg",
            ["Ability Cast"] = "Assets/Runtime/Audio/Clips/Combat/ability_cast_01.ogg",
            ["Enemy Telegraph"] = "Assets/Runtime/Audio/Clips/Combat/enemy_telegraph_01.ogg",
            ["Impact Slash"] = "Assets/Runtime/Audio/Clips/Combat/impact_slash_01.ogg",
            ["Impact Charge"] = "Assets/Runtime/Audio/Clips/Combat/impact_charge_01.ogg",
            ["Impact Slam"] = "Assets/Runtime/Audio/Clips/Combat/impact_slam_01.ogg",
            ["Impact Beam"] = "Assets/Runtime/Audio/Clips/Combat/impact_beam_01.ogg",
            ["Impact Warp"] = "Assets/Runtime/Audio/Clips/Combat/impact_warp_01.ogg",
            ["Heal"] = "Assets/Runtime/Audio/Clips/Combat/heal_01.ogg",
            ["Room Cleared"] = "Assets/Runtime/Audio/Clips/Stingers/room_cleared.ogg",
            ["Boss Started"] = "Assets/Runtime/Audio/Clips/Stingers/boss_started.ogg",
            ["Run Death"] = "Assets/Runtime/Audio/Clips/Stingers/run_death.ogg",
            ["Run Victory"] = "Assets/Runtime/Audio/Clips/Stingers/run_victory.ogg",
            ["Level Up"] = "Assets/Runtime/Audio/Clips/Ui/level_up_01.ogg",
            ["Offering Taken"] = "Assets/Runtime/Audio/Clips/Ui/confirm_01.ogg",
            ["Shop Purchase"] = "Assets/Runtime/Audio/Clips/Ui/coins_01.ogg",
            ["Shop Deny"] = "Assets/Runtime/Audio/Clips/Ui/deny_01.ogg",
            ["Door Open"] = "Assets/Runtime/Audio/Clips/Ui/door_open_01.ogg",
            ["Door Close"] = "Assets/Runtime/Audio/Clips/Ui/door_close_01.ogg",
            ["Interact Accept"] = "Assets/Runtime/Audio/Clips/Ui/click_01.ogg",
            ["Screen Open"] = "Assets/Runtime/Audio/Clips/Ui/screen_open_01.ogg",
            ["Screen Close"] = "Assets/Runtime/Audio/Clips/Ui/screen_close_01.ogg",
            ["Hub Bed"] = "Assets/Runtime/Audio/Clips/Ambience/hub_bed.ogg",
            ["Dungeon Bed"] = "Assets/Runtime/Audio/Clips/Ambience/dungeon_bed.ogg",
            ["Shop Bed"] = "Assets/Runtime/Audio/Clips/Ambience/shop_bed.ogg",
            ["Boss Bed"] = "Assets/Runtime/Audio/Clips/Ambience/boss_bed.ogg",
            ["Boss Music"] = "Assets/Runtime/Audio/Clips/Music/boss_music.ogg",
            // Assignment points for sourced loops (clips may be missing until Asset Store pass).
            ["Hub Music"] = "Assets/Runtime/Audio/Clips/Music/hub_music.ogg",
            ["Encounter Music"] = "Assets/Runtime/Audio/Clips/Music/encounter_music.ogg",
            ["Calm Music"] = "Assets/Runtime/Audio/Clips/Music/calm_music.ogg",
        };

        [MenuItem("Tools/Audio/Rebind SoundCue Resources")]
        public static void RebindFromMenu()
        {
            RebindAll();
        }

        public static void RebindAll()
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Runtime/Audio/Clips" }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh();

            var rebound = 0;
            var missing = 0;
            foreach (var pair in CueToClipPath)
            {
                var cuePath = $"Assets/Runtime/Audio/Cues/{pair.Key}.asset";
                var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(cuePath);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(pair.Value);
                if (cue == null || clip == null)
                {
                    // Music beds may ship as cue-only assignment points until loops are sourced.
                    var pendingMusic = pair.Key is "Hub Music" or "Encounter Music" or "Calm Music";
                    var message =
                        $"AudioCueBinder missing cue/clip: {pair.Key} -> {pair.Value} (cueNull={cue == null}, clipNull={clip == null})";
                    if (pendingMusic && cue != null)
                    {
                        Debug.LogWarning($"{message} — drop clip then rebind.");
                    }
                    else
                    {
                        Debug.LogError(message);
                    }

                    missing++;
                    continue;
                }

                var so = new SerializedObject(cue);
                var resource = so.FindProperty("resource");
                resource.objectReferenceValue = clip;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(cue);
                rebound++;
                Debug.Log($"Rebound {pair.Key} -> {clip.name} ({clip.samples} samples)");
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"AudioCueBinder done. rebound={rebound} missing={missing}");
        }
    }
}

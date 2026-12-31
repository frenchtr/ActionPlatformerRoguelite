using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor
{
    /// <summary>
    /// Reimports hand-dropped CC0 clips and rewrites SoundCue.resource / variants with
    /// Editor-correct fileIDs so playback works in Play Mode. First path is primary;
    /// additional paths become the code-side take pool until an ARC is authored.
    /// Cues whose resource is already a non-clip AudioResource, including the sword
    /// Audio Random Containers, Player Dash, Hit Confirm, and Player Hurt, are left alone.
    /// Does not change <see cref="SoundCue"/> bus or volume. Impact, whoosh, and foley routing stays put.
    /// </summary>
    public static class AudioCueBinder
    {
        /// <summary>Player melee family. Disjoint from <see cref="CombatSfxPools.EnemySlashFamily"/>.</summary>
        public static readonly string[] PlayerSwingClipPaths = CombatSfxPools.PlayerSwing;

        /// <summary>Enemy slash family. Disjoint from <see cref="CombatSfxPools.PlayerSwing"/>.</summary>
        public static readonly string[] EnemySlashClipPaths = CombatSfxPools.EnemySlashFamily;

        private static readonly Dictionary<string, string[]> CueToClipPaths = new()
        {
            ["Player Swing"] = CombatSfxPools.PlayerSwing,
            ["Player Dash Swing"] = CombatSfxPools.PlayerDashSwing,
            // Player Dash is an Audio Random Container. Do not rebind it onto a clip pool.
            ["Player Block"] = CombatSfxPools.PlayerBlock,
            ["Player Timed Block"] = CombatSfxPools.PlayerTimedBlock,
            ["Player Parry"] = CombatSfxPools.PlayerParry,
            ["Player Riposte"] = CombatSfxPools.PlayerRiposte,
            ["Player Jump"] = new[] { "Assets/Runtime/Content/Audio/Clips/Player/jump_01.ogg" },
            ["Player Wall Jump"] = new[] { "Assets/Runtime/Content/Audio/Clips/Player/wall_jump_01.ogg" },
            ["Player Land"] = new[]
            {
                "Assets/Runtime/Content/Audio/Clips/Player/land_01.ogg",
                "Assets/Runtime/Content/Audio/Clips/Player/land_02.ogg",
            },
            ["Footstep"] = new[]
            {
                "Assets/Runtime/Content/Audio/Clips/Player/footstep_01.ogg",
                "Assets/Runtime/Content/Audio/Clips/Player/footstep_02.ogg",
                "Assets/Runtime/Content/Audio/Clips/Player/footstep_03.ogg",
                "Assets/Runtime/Content/Audio/Clips/Player/footstep_04.ogg",
                "Assets/Runtime/Content/Audio/Clips/Player/footstep_05.ogg",
            },
            ["Hit Confirm"] = CombatSfxPools.BodyHit,
            ["Player Hurt"] = CombatSfxPools.BodyHit,
            ["Player Death"] = new[]
            {
                "Assets/Runtime/Content/Audio/Clips/Combat/player_death_01.ogg",
                "Assets/Runtime/Content/Audio/Clips/Combat/player_death_02.ogg",
            },
            ["Enemy Death"] = new[]
            {
                "Assets/Runtime/Content/Audio/Clips/Combat/enemy_death_01.ogg",
                "Assets/Runtime/Content/Audio/Clips/Combat/enemy_death_02.ogg",
                "Assets/Runtime/Content/Audio/Clips/Combat/enemy_death_03.ogg",
            },
            ["Ability Cast"] = new[]
            {
                "Assets/Runtime/Content/Audio/Clips/Combat/ability_cast_01.ogg",
                "Assets/Runtime/Content/Audio/Clips/Combat/ability_cast_02.ogg",
            },
            ["Enemy Telegraph"] = CombatSfxPools.EnemyTelegraph,
            // Enemy melee active — dedicated enemy slash takes (not player swing duplicates).
            ["Impact Slash"] = CombatSfxPools.EnemyMeleeSlash,
            ["Impact Charge"] = new[]
            {
                "Assets/Runtime/Content/Audio/Clips/Combat/impact_charge_01.ogg",
                "Assets/Runtime/Content/Audio/Clips/Combat/impact_charge_02.ogg",
            },
            ["Impact Slam"] = new[]
            {
                "Assets/Runtime/Content/Audio/Clips/Combat/impact_slam_01.ogg",
                "Assets/Runtime/Content/Audio/Clips/Combat/impact_slam_02.ogg",
            },
            ["Impact Beam"] = new[] { "Assets/Runtime/Content/Audio/Clips/Combat/impact_beam_01.ogg" },
            ["Impact Warp"] = new[] { "Assets/Runtime/Content/Audio/Clips/Combat/impact_warp_01.ogg" },
            ["Heal"] = new[] { "Assets/Runtime/Content/Audio/Clips/Combat/heal_01.ogg" },
            ["Room Cleared"] = new[] { "Assets/Runtime/Content/Audio/Clips/Stingers/room_cleared.ogg" },
            ["Boss Started"] = new[] { "Assets/Runtime/Content/Audio/Clips/Stingers/boss_started.ogg" },
            ["Run Death"] = new[] { "Assets/Runtime/Content/Audio/Clips/Stingers/run_death.ogg" },
            ["Run Victory"] = new[] { "Assets/Runtime/Content/Audio/Clips/Stingers/run_victory.ogg" },
            ["Level Up"] = new[] { "Assets/Runtime/Content/Audio/Clips/Ui/level_up_01.ogg" },
            ["Offering Taken"] = new[] { "Assets/Runtime/Content/Audio/Clips/Ui/confirm_01.ogg" },
            ["Shop Purchase"] = new[] { "Assets/Runtime/Content/Audio/Clips/Ui/coins_01.ogg" },
            ["Shop Deny"] = new[] { "Assets/Runtime/Content/Audio/Clips/Ui/deny_01.ogg" },
            ["Door Open"] = new[]
            {
                "Assets/Runtime/Content/Audio/Clips/Ui/door_open_01.ogg",
                "Assets/Runtime/Content/Audio/Clips/Ui/door_open_02.ogg",
            },
            ["Door Close"] = new[]
            {
                "Assets/Runtime/Content/Audio/Clips/Ui/door_close_01.ogg",
                "Assets/Runtime/Content/Audio/Clips/Ui/door_close_02.ogg",
            },
            ["Interact Accept"] = new[] { "Assets/Runtime/Content/Audio/Clips/Ui/click_01.ogg" },
            ["Screen Open"] = new[] { "Assets/Runtime/Content/Audio/Clips/Ui/screen_open_01.ogg" },
            ["Screen Close"] = new[] { "Assets/Runtime/Content/Audio/Clips/Ui/screen_close_01.ogg" },
            ["Hub Bed"] = new[] { "Assets/Runtime/Content/Audio/Clips/Ambience/hub_bed.ogg" },
            ["Dungeon Bed"] = new[] { "Assets/Runtime/Content/Audio/Clips/Ambience/dungeon_bed.ogg" },
            ["Shop Bed"] = new[] { "Assets/Runtime/Content/Audio/Clips/Ambience/shop_bed.ogg" },
            ["Boss Bed"] = new[] { "Assets/Runtime/Content/Audio/Clips/Ambience/boss_bed.ogg" },
            // Music beds (see Clips/Music/TEMP_MUSIC_BEDS.md). Encounter ≠ Boss; replace in place, then rebind.
            ["Boss Music"] = new[] { "Assets/Runtime/Content/Audio/Clips/Music/boss_music.ogg" },
            ["Hub Music"] = new[] { "Assets/Runtime/Content/Audio/Clips/Music/hub_music.ogg" },
            ["Encounter Music"] = new[] { "Assets/Runtime/Content/Audio/Clips/Music/encounter_music.ogg" },
            ["Calm Music"] = new[] { "Assets/Runtime/Content/Audio/Clips/Music/calm_music.ogg" },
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
                foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Runtime/Content/Audio/Clips" }))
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
            foreach (var pair in CueToClipPaths)
            {
                var cuePath = $"Assets/Runtime/Content/Audio/Cues/{pair.Key}.asset";
                var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(cuePath);
                if (cue == null)
                {
                    Debug.LogError($"AudioCueBinder missing cue: {pair.Key} at {cuePath}");
                    missing++;
                    continue;
                }

                var clips = new List<AudioClip>(pair.Value.Length);
                var pathsMissing = false;
                for (var i = 0; i < pair.Value.Length; i++)
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(pair.Value[i]);
                    if (clip == null)
                    {
                        var message = $"AudioCueBinder missing clip: {pair.Key} -> {pair.Value[i]}";
                        Debug.LogError(message);

                        pathsMissing = true;
                        continue;
                    }

                    clips.Add(clip);
                }

                if (pathsMissing || clips.Count == 0)
                {
                    missing++;
                    continue;
                }

                if (cue.Resource != null && cue.Resource is not AudioClip)
                {
                    Debug.Log($"Skipped {pair.Key}: resource is an Audio Random Container");
                    continue;
                }

                var so = new SerializedObject(cue);
                var resource = so.FindProperty("resource");
                var variants = so.FindProperty("variants");
                resource.objectReferenceValue = clips[0];
                variants.arraySize = clips.Count - 1;
                for (var i = 1; i < clips.Count; i++)
                {
                    variants.GetArrayElementAtIndex(i - 1).objectReferenceValue = clips[i];
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(cue);
                rebound++;
                Debug.Log($"Rebound {pair.Key} -> {clips.Count} take(s), primary={clips[0].name}");
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"AudioCueBinder done. rebound={rebound} missing={missing}");
        }
    }
}

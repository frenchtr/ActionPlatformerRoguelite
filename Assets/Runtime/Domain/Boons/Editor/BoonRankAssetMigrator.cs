using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Boons
{
    public static class BoonRankAssetMigrator
    {
        [MenuItem("Action Platformer/Boons/Migrate Rarity And Ranks")]
        public static void Migrate()
        {
            var guids = new List<string>();
            guids.AddRange(AssetDatabase.FindAssets("t:RelicDefinition"));
            guids.AddRange(AssetDatabase.FindAssets("t:StatUpgradeBoon"));
            guids.AddRange(AssetDatabase.FindAssets("t:WeaponDamageBoon"));
            guids.AddRange(AssetDatabase.FindAssets("t:AbilityCooldownBoon"));
            guids.AddRange(AssetDatabase.FindAssets("t:MaxHealthBoon"));
            guids.AddRange(AssetDatabase.FindAssets("t:EvolutionDefinition"));

            var written = 0;
            for (var i = 0; i < guids.Count; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (asset != null && Apply(asset))
                {
                    written++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Migrated rarity and ranks on {written} Boon assets.");
        }

        private static bool Apply(ScriptableObject asset)
        {
            if (asset == null)
            {
                return false;
            }

            var listed = BoonRankCatalog.TryGet(asset.name, out var spec);
            if (!listed)
            {
                if (asset is RelicDefinition)
                {
                    spec = BoonRankCatalog.UnlistedRelic;
                }
                else if (asset is EvolutionDefinition)
                {
                    spec = new BoonRankSpec(
                        BoonRarity.Epic,
                        1,
                        BoonRankMode.Additive,
                        System.Array.Empty<float>(),
                        string.Empty,
                        System.Array.Empty<BuildTag>(),
                        System.Array.Empty<BuildTag>(),
                        System.Array.Empty<BuildTag>());
                }
                else
                {
                    return false;
                }
            }

            var serialized = new SerializedObject(asset);
            SetEnum(serialized, "rarity", (int)spec.Rarity);
            if (asset is not EvolutionDefinition)
            {
                SetInt(serialized, "maxStacks", spec.RankCap);
                SetEnum(serialized, "rankMode", (int)spec.RankMode);
                SetFloats(serialized, "rankValues", spec.RankValues);
                SetString(serialized, "rankDescriptionFormat", spec.RankDescriptionFormat);
                SetBool(serialized, "isUnique", false);
            }

            if (listed)
            {
                SetEnums(serialized, "tags", spec.Tags);
                if (asset is RelicDefinition)
                {
                    SetEnums(serialized, "leanToward", spec.LeanToward);
                    SetEnums(serialized, "drop", spec.Drop);
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return true;
        }

        private static void SetInt(SerializedObject serialized, string name, int value)
        {
            var property = serialized.FindProperty(name);
            if (property != null)
            {
                property.intValue = value;
            }
        }

        private static void SetEnum(SerializedObject serialized, string name, int value)
        {
            var property = serialized.FindProperty(name);
            if (property != null)
            {
                property.enumValueIndex = value;
            }
        }

        private static void SetBool(SerializedObject serialized, string name, bool value)
        {
            var property = serialized.FindProperty(name);
            if (property != null)
            {
                property.boolValue = value;
            }
        }

        private static void SetString(SerializedObject serialized, string name, string value)
        {
            var property = serialized.FindProperty(name);
            if (property != null)
            {
                property.stringValue = value ?? string.Empty;
            }
        }

        private static void SetFloats(SerializedObject serialized, string name, float[] values)
        {
            var property = serialized.FindProperty(name);
            if (property == null || !property.isArray)
            {
                return;
            }

            values ??= System.Array.Empty<float>();
            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).floatValue = values[i];
            }
        }

        private static void SetEnums(SerializedObject serialized, string name, BuildTag[] values)
        {
            var property = serialized.FindProperty(name);
            if (property == null || !property.isArray)
            {
                return;
            }

            values ??= System.Array.Empty<BuildTag>();
            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).enumValueIndex = (int)values[i];
            }
        }
    }
}

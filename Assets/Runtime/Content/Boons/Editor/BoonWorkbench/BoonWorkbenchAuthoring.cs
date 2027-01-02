using System.Collections.Generic;
using System.IO;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor
{
    /// <summary>
    /// Links and pools existing Boon assets. New assets come from <see cref="BoonFactory"/>.
    /// Every method applies changes to disk.
    /// </summary>
    public static class BoonWorkbenchAuthoring
    {
        public static bool AttachPresentation(BoonTemplate template, BoonPresentation presentation, out string error)
        {
            error = null;
            if (template == null || presentation == null)
            {
                error = "Choose a BoonPresentation asset.";
                return false;
            }

            var serialized = new SerializedObject(presentation);
            var templateProperty = serialized.FindProperty("template");
            if (templateProperty != null)
            {
                templateProperty.objectReferenceValue = template;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(presentation);
            BoonFactory.AddToPrimaryCatalog(presentation);
            AssetDatabase.SaveAssets();
            return true;
        }

        public static bool SetCatalogMembership(
            BoonPresentationCatalog catalog,
            BoonPresentation presentation,
            bool member,
            out string error)
        {
            error = null;
            if (catalog == null || presentation == null)
            {
                error = "Missing catalog or presentation.";
                return false;
            }

            if (!BoonFactory.SetListMembership(catalog, "presentations", presentation, member, out error))
            {
                return false;
            }

            AssetDatabase.SaveAssets();
            return true;
        }

        public static bool SetProviderMembership(
            BoonPoolRef pool,
            ScriptableObject boon,
            bool member,
            out string error)
        {
            error = null;
            if (pool == null || pool.Provider == null || boon == null)
            {
                error = "Missing provider or Boon.";
                return false;
            }

            Undo.RecordObject(pool.Provider, member ? "Add Boon to pool" : "Remove Boon from pool");
            if (!BoonFactory.SetListMembership(pool.Provider, pool.ListProperty, boon, member, out error))
            {
                return false;
            }

            SyncWeightEntry(pool.Provider, boon, member, member ? 1f : 0f);
            AssetDatabase.SaveAssets();
            return true;
        }

        public static bool SetProviderWeight(
            BoonPoolRef pool,
            ScriptableObject boon,
            float weight,
            out string error)
        {
            error = null;
            if (pool == null || pool.Provider == null || boon == null)
            {
                error = "Missing provider or Boon.";
                return false;
            }

            Undo.RecordObject(pool.Provider, "Change pool weight");
            if (!SyncWeightEntry(pool.Provider, boon, true, weight))
            {
                error = pool.Provider.name + " has no weights list.";
                return false;
            }

            AssetDatabase.SaveAssets();
            return true;
        }

        public static bool SetProviderWeights(
            BoonPoolRef pool,
            IReadOnlyList<ScriptableObject> boons,
            IReadOnlyList<float> weights,
            out string error)
        {
            error = null;
            if (pool == null || pool.Provider == null || boons == null || weights == null || boons.Count != weights.Count)
            {
                error = "Missing provider or weights.";
                return false;
            }

            Undo.RecordObject(pool.Provider, "Change pool weights");
            for (var i = 0; i < boons.Count; i++)
            {
                if (boons[i] == null || !SyncWeightEntry(pool.Provider, boons[i], true, weights[i]))
                {
                    error = pool.Provider.name + " has no weights list.";
                    return false;
                }
            }

            AssetDatabase.SaveAssets();
            return true;
        }

        public static string GetProviderName(BoonPoolRef pool)
        {
            if (pool == null || pool.Provider == null)
            {
                return string.Empty;
            }

            var name = pool.Provider.name ?? string.Empty;
            pool.Label = name;
            return name;
        }

        public static bool SetProviderName(BoonPoolRef pool, string name, out string error)
        {
            error = null;
            if (pool == null || pool.Provider == null)
            {
                error = "Missing provider.";
                return false;
            }

            var trimmed = (name ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                error = "Pool name cannot be empty.";
                return false;
            }

            if (trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                error = "Pool name contains characters that cannot be used in a file name.";
                return false;
            }

            if (string.Equals(pool.Provider.name, trimmed, System.StringComparison.Ordinal))
            {
                pool.Label = trimmed;
                return true;
            }

            var path = AssetDatabase.GetAssetPath(pool.Provider);
            if (string.IsNullOrEmpty(path))
            {
                error = pool.Provider.name + " is not a project asset.";
                return false;
            }

            Undo.RegisterCompleteObjectUndo(pool.Provider, "Rename pool");
            var renameError = AssetDatabase.RenameAsset(path, trimmed);
            if (!string.IsNullOrEmpty(renameError))
            {
                error = renameError;
                return false;
            }

            AssetDatabase.SaveAssets();
            pool.Label = pool.Provider.name;
            return true;
        }

        [InitializeOnLoadMethod]
        private static void RegisterProviderRenameUndoSync()
        {
            Undo.undoRedoPerformed -= SyncProviderAssetNamesAfterUndo;
            Undo.undoRedoPerformed += SyncProviderAssetNamesAfterUndo;
        }

        public static void SyncProviderAssetNamesAfterUndo()
        {
            SyncProviderAssetNames<TravisRFrench.ActionPlatformerRoguelite.Content.Offerings.OfferingPool>();
            SyncProviderAssetNames<TravisRFrench.ActionPlatformerRoguelite.Content.Boons.StaticBoonProvider>();
            SyncProviderAssetNames<TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics.RelicBoonProvider>();
            SyncProviderAssetNames<TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions.EvolveBoonProvider>();
        }

        private static void SyncProviderAssetNames<T>()
            where T : ScriptableObject
        {
            foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset == null || string.IsNullOrEmpty(asset.name))
                {
                    continue;
                }

                var fileName = Path.GetFileNameWithoutExtension(path);
                if (string.Equals(fileName, asset.name, System.StringComparison.Ordinal))
                {
                    continue;
                }

                AssetDatabase.RenameAsset(path, asset.name);
            }
        }

        public static string GetProviderDescription(BoonPoolRef pool)
        {
            if (pool == null)
            {
                return string.Empty;
            }

            var description = BoonWorkbenchIndex.ReadProviderDescription(pool.Provider);
            pool.Description = description;
            return description;
        }

        public static bool SetProviderDescription(BoonPoolRef pool, string description, out string error)
        {
            error = null;
            if (pool == null || pool.Provider == null)
            {
                error = "Missing provider.";
                return false;
            }

            var serialized = new SerializedObject(pool.Provider);
            var property = serialized.FindProperty("description");
            if (property == null)
            {
                error = pool.Provider.name + " has no description field.";
                return false;
            }

            Undo.RecordObject(pool.Provider, "Change pool description");
            property.stringValue = description ?? string.Empty;
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(pool.Provider);
            AssetDatabase.SaveAssets();
            pool.Description = property.stringValue;
            return true;
        }

        public static bool TryGetProviderKind(BoonPoolRef pool, out BoonKind kind)
        {
            kind = BoonKind.StatUpgrade;
            if (pool == null || pool.Provider == null)
            {
                return false;
            }

            var serialized = new SerializedObject(pool.Provider);
            var property = serialized.FindProperty("kind");
            if (property == null)
            {
                return false;
            }

            kind = property.intValue == 0 ? BoonKind.StatUpgrade : (BoonKind)property.intValue;
            return true;
        }

        public static bool SetProviderKind(BoonPoolRef pool, BoonKind kind, out string error)
        {
            error = null;
            if (pool == null || pool.Provider == null)
            {
                error = "Missing provider.";
                return false;
            }

            var serialized = new SerializedObject(pool.Provider);
            var property = serialized.FindProperty("kind");
            if (property == null)
            {
                error = pool.Provider.name + " has no kind field.";
                return false;
            }

            Undo.RecordObject(pool.Provider, "Change pool kind");
            property.intValue = (int)kind;
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(pool.Provider);
            AssetDatabase.SaveAssets();
            return true;
        }

        public static bool TryGetProviderMetaProgression(BoonPoolRef pool, out MetaProgressionService metaProgression)
        {
            metaProgression = null;
            if (pool == null || pool.Provider == null)
            {
                return false;
            }

            var serialized = new SerializedObject(pool.Provider);
            var property = serialized.FindProperty("metaProgression");
            if (property == null)
            {
                return false;
            }

            metaProgression = property.objectReferenceValue as MetaProgressionService;
            return true;
        }

        public static bool SetProviderMetaProgression(
            BoonPoolRef pool,
            MetaProgressionService metaProgression,
            out string error)
        {
            error = null;
            if (pool == null || pool.Provider == null)
            {
                error = "Missing provider.";
                return false;
            }

            var serialized = new SerializedObject(pool.Provider);
            var property = serialized.FindProperty("metaProgression");
            if (property == null)
            {
                error = pool.Provider.name + " has no meta progression field.";
                return false;
            }

            Undo.RecordObject(pool.Provider, "Change pool meta progression");
            property.objectReferenceValue = metaProgression;
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(pool.Provider);
            AssetDatabase.SaveAssets();
            return true;
        }

        public static float GetProviderWeight(BoonPoolRef pool, ScriptableObject boon)
        {
            if (pool == null || pool.Provider is not Domain.Boons.IBoonWeightSource source || boon is not Domain.Boons.IBoon iboon)
            {
                return 1f;
            }

            return source.GetWeight(iboon);
        }

        private static bool SyncWeightEntry(ScriptableObject provider, ScriptableObject boon, bool member, float weight)
        {
            var serialized = new SerializedObject(provider);
            var list = serialized.FindProperty("weights");
            if (list == null || !list.isArray)
            {
                return false;
            }

            var found = -1;
            for (var i = 0; i < list.arraySize; i++)
            {
                var entry = list.GetArrayElementAtIndex(i);
                var reference = entry.FindPropertyRelative("boon");
                if (reference != null && ReferenceEquals(reference.objectReferenceValue, boon))
                {
                    found = i;
                    break;
                }
            }

            if (!member)
            {
                if (found >= 0)
                {
                    list.DeleteArrayElementAtIndex(found);
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(provider);
                }

                return true;
            }

            if (found < 0)
            {
                list.arraySize++;
                found = list.arraySize - 1;
            }

            var target = list.GetArrayElementAtIndex(found);
            var boonProperty = target.FindPropertyRelative("boon");
            var weightProperty = target.FindPropertyRelative("weight");
            if (boonProperty != null)
            {
                boonProperty.objectReferenceValue = boon;
            }

            if (weightProperty != null)
            {
                weightProperty.floatValue = weight < 0f ? 0f : weight;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(provider);
            return true;
        }

        /// <summary>
        /// Effect assets plus nested ScriptableObjects that Tune can edit, such as condition templates.
        /// </summary>
        public static void CollectTuneAssets(
            IReadOnlyList<EffectTemplate> effects,
            List<UnityEngine.Object> into)
        {
            if (effects == null || into == null)
            {
                return;
            }

            var visited = new HashSet<ScriptableObject>();
            for (var i = 0; i < effects.Count; i++)
            {
                CollectReferencedAssets(effects[i], into, visited);
            }
        }

        private static void CollectReferencedAssets(
            ScriptableObject target,
            List<UnityEngine.Object> into,
            HashSet<ScriptableObject> visited)
        {
            if (target == null || !visited.Add(target))
            {
                return;
            }

            if (!into.Contains(target))
            {
                into.Add(target);
            }

            var serialized = new SerializedObject(target);
            var iterator = serialized.GetIterator();
            var enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = true;
                if (iterator.propertyType != SerializedPropertyType.ObjectReference)
                {
                    continue;
                }

                var referenced = iterator.objectReferenceValue as ScriptableObject;
                if (referenced != null && referenced != target)
                {
                    CollectReferencedAssets(referenced, into, visited);
                }
            }
        }
    }
}

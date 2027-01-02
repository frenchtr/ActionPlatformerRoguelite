using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor
{
    /// <summary>
    /// The one place that creates Boon assets. Every tool that makes a Boon, presentation,
    /// relic, or evolution goes through here so the asset, folder, id, defaults, catalog,
    /// and provider pool rules stay the same. Editor-only.
    /// </summary>
    public static class BoonFactory
    {
        public const string TemplatesFolder = "Assets/Runtime/Content/Offerings";
        public const string PresentationsFolder = "Assets/Runtime/Content/Boons";
        public const string RelicsFolder = "Assets/Runtime/Content/Boons/Relics";
        public const string EvolutionsFolder = "Assets/Runtime/Content/Boons/Evolutions";
        public const string CatalogPath = "Assets/Runtime/Content/Boons/Resources/Boon Presentation Catalog.asset";
        public const string RelicProviderPath = "Assets/Runtime/Content/Boons/Relics/Relic Offering Provider.asset";
        public const string EvolveProviderPath = "Assets/Runtime/Content/Boons/Evolutions/Evolve Offering Provider.asset";
        public const string StatProviderPath = "Assets/Runtime/Content/Offerings/Stat Upgrade Provider.asset";
        public const string AbilityProviderPath = "Assets/Runtime/Content/Offerings/Ability Upgrade Provider.asset";
        public const string WeaponProviderPath = "Assets/Runtime/Content/Offerings/Weapon Upgrade Provider.asset";

        public static bool IsSingleAssetKind(BoonKind kind)
        {
            return kind == BoonKind.Relic || kind == BoonKind.Evolve;
        }

        public static string ToId(string displayName)
        {
            var builder = new StringBuilder();
            var pendingDash = false;
            var text = (displayName ?? string.Empty).Trim();
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (char.IsLetterOrDigit(c))
                {
                    if (pendingDash && builder.Length > 0)
                    {
                        builder.Append('-');
                    }

                    builder.Append(char.ToLowerInvariant(c));
                    pendingDash = false;
                }
                else
                {
                    pendingDash = true;
                }
            }

            return builder.ToString();
        }

        public static string PresentationPathFor(string boonName)
        {
            return PresentationsFolder + "/" + boonName + " Presentation.asset";
        }

        public static bool TryCreate(
            BoonKind kind,
            string displayName,
            BoonRarity rarity,
            int rankCap,
            BoonRankMode rankMode,
            Sprite icon,
            BoonWorkbenchIndex index,
            out ScriptableObject created,
            out string error)
        {
            created = null;
            var name = (displayName ?? string.Empty).Trim();
            if (!ValidateNewName(name, index, out error))
            {
                return false;
            }

            var id = ToId(name);
            if (index != null && index.ContainsId(id))
            {
                error = "A Boon with id '" + id + "' already exists.";
                return false;
            }

            if (kind == BoonKind.Relic)
            {
                return TryCreateRelic(id, name, rarity, rankCap, rankMode, icon, out created, out error);
            }

            if (kind == BoonKind.Evolve)
            {
                return TryCreateEvolution(id, name, rarity, icon, out created, out error);
            }

            return TryCreateTemplate(kind, name, rarity, rankCap, rankMode, icon, out created, out error);
        }

        public static bool TryDuplicate(
            ScriptableObject source,
            string newDisplayName,
            BoonWorkbenchIndex index,
            out ScriptableObject clone,
            out string error)
        {
            clone = null;
            if (source == null)
            {
                error = "No source Boon is selected.";
                return false;
            }

            var name = (newDisplayName ?? string.Empty).Trim();
            if (!ValidateNewName(name, index, out error))
            {
                return false;
            }

            var id = ToId(name);
            if (index != null && index.ContainsId(id))
            {
                error = "A Boon with id '" + id + "' already exists.";
                return false;
            }

            if (source is BoonTemplate template)
            {
                return TryDuplicateTemplate(template, id, name, index, out clone, out error);
            }

            if (source is RelicDefinition relic)
            {
                return TryDuplicateRelic(relic, id, name, out clone, out error);
            }

            if (source is EvolutionDefinition evolution)
            {
                return TryDuplicateEvolution(evolution, id, name, out clone, out error);
            }

            error = "Unsupported Boon asset type '" + source.GetType().Name + "'.";
            return false;
        }

        public static BoonPresentation CreatePresentationFor(BoonTemplate template, out string error)
        {
            error = null;
            if (template == null)
            {
                error = "No template selected.";
                return null;
            }

            var path = AssetDatabase.GenerateUniqueAssetPath(PresentationPathFor(template.name));
            var presentation = ScriptableObject.CreateInstance<BoonPresentation>();
            AssetDatabase.CreateAsset(presentation, path);
            var serialized = new SerializedObject(presentation);
            SetObject(serialized, "template", template);
            SetString(serialized, "displayName", template.name);
            SetString(serialized, "rankTextFormat", "Rank {0}");
            SetDefaultRankBinding(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(presentation);
            AddToPrimaryCatalog(presentation);
            AssetDatabase.SaveAssets();
            return presentation;
        }

        private static bool TryCreateTemplate(
            BoonKind kind,
            string name,
            BoonRarity rarity,
            int rankCap,
            BoonRankMode rankMode,
            Sprite icon,
            out ScriptableObject created,
            out string error)
        {
            created = null;
            error = null;
            var templatePath = TemplatesFolder + "/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(templatePath) != null)
            {
                error = "An asset already exists at " + templatePath + ".";
                return false;
            }

            var presentationPath = PresentationPathFor(name);
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(presentationPath) != null)
            {
                error = "An asset already exists at " + presentationPath + ".";
                return false;
            }

            EnsureFolder(PresentationsFolder);
            EnsureFolder(TemplatesFolder);

            var template = ScriptableObject.CreateInstance<BoonTemplate>();
            AssetDatabase.CreateAsset(template, templatePath);
            var serialized = new SerializedObject(template);
            SetEnum(serialized, "kind", (int)kind);
            SetEnum(serialized, "rarity", (int)rarity);
            SetInt(serialized, "maxStacks", Mathf.Max(0, rankCap));
            SetBool(serialized, "isUnique", false);
            SetEnum(serialized, "rankMode", (int)rankMode);
            SetRankValues(serialized, rankMode, rankCap);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(template);

            var presentation = ScriptableObject.CreateInstance<BoonPresentation>();
            AssetDatabase.CreateAsset(presentation, presentationPath);
            var presentationSerialized = new SerializedObject(presentation);
            SetObject(presentationSerialized, "template", template);
            SetString(presentationSerialized, "displayName", name);
            SetString(presentationSerialized, "rankTextFormat", "Rank {0}");
            SetDefaultRankBinding(presentationSerialized);
            if (icon != null)
            {
                SetObject(presentationSerialized, "icon", icon);
            }

            presentationSerialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(presentation);

            AddToPrimaryCatalog(presentation);
            AddToProvider(ProviderPathFor(kind), "offerings", template);

            AssetDatabase.SaveAssets();
            created = template;
            return true;
        }

        private static bool TryCreateRelic(
            string id,
            string name,
            BoonRarity rarity,
            int rankCap,
            BoonRankMode rankMode,
            Sprite icon,
            out ScriptableObject created,
            out string error)
        {
            created = null;
            error = null;
            var path = RelicsFolder + "/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
            {
                error = "An asset already exists at " + path + ".";
                return false;
            }

            EnsureFolder(RelicsFolder);
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            AssetDatabase.CreateAsset(relic, path);
            var serialized = new SerializedObject(relic);
            SetString(serialized, "id", id);
            SetString(serialized, "displayName", name);
            SetEnum(serialized, "rarity", (int)rarity);
            SetInt(serialized, "maxStacks", Mathf.Max(1, rankCap));
            SetEnum(serialized, "rankMode", (int)rankMode);
            SetRankValues(serialized, rankMode, rankCap);
            if (icon != null)
            {
                SetObject(serialized, "icon", icon);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(relic);
            AddToProvider(RelicProviderPath, "relics", relic);
            AssetDatabase.SaveAssets();
            created = relic;
            return true;
        }

        private static bool TryCreateEvolution(
            string id,
            string name,
            BoonRarity rarity,
            Sprite icon,
            out ScriptableObject created,
            out string error)
        {
            created = null;
            error = null;
            var path = EvolutionsFolder + "/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
            {
                error = "An asset already exists at " + path + ".";
                return false;
            }

            EnsureFolder(EvolutionsFolder);
            var evolution = ScriptableObject.CreateInstance<EvolutionDefinition>();
            AssetDatabase.CreateAsset(evolution, path);
            var serialized = new SerializedObject(evolution);
            SetString(serialized, "id", id);
            SetString(serialized, "displayName", name);
            SetEnum(serialized, "rarity", (int)rarity);
            if (icon != null)
            {
                SetObject(serialized, "icon", icon);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(evolution);
            AddToProvider(EvolveProviderPath, "evolutions", evolution);
            AssetDatabase.SaveAssets();
            created = evolution;
            return true;
        }

        private static bool TryDuplicateTemplate(
            BoonTemplate source,
            string id,
            string name,
            BoonWorkbenchIndex index,
            out ScriptableObject clone,
            out string error)
        {
            clone = null;
            error = null;
            var sourcePath = AssetDatabase.GetAssetPath(source);
            var folder = string.IsNullOrEmpty(sourcePath) ? TemplatesFolder : Path.GetDirectoryName(sourcePath).Replace('\\', '/');
            var templatePath = folder + "/" + name + ".asset";
            var presentationPath = PresentationPathFor(name);
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(templatePath) != null)
            {
                error = "An asset already exists at " + templatePath + ".";
                return false;
            }

            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(presentationPath) != null)
            {
                error = "An asset already exists at " + presentationPath + ".";
                return false;
            }

            EnsureFolder(folder);
            EnsureFolder(PresentationsFolder);

            var templateClone = ScriptableObject.CreateInstance<BoonTemplate>();
            EditorUtility.CopySerialized(source, templateClone);
            AssetDatabase.CreateAsset(templateClone, templatePath);
            var templateSerialized = new SerializedObject(templateClone);
            DuplicateEmbeddedEffects(source, templateSerialized, templateClone);
            templateSerialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(templateClone);

            var sourcePresentation = index != null ? FirstPresentation(index, source) : null;
            if (sourcePresentation != null)
            {
                var presentationClone = ScriptableObject.CreateInstance<BoonPresentation>();
                EditorUtility.CopySerialized(sourcePresentation, presentationClone);
                AssetDatabase.CreateAsset(presentationClone, presentationPath);
                var presentationSerialized = new SerializedObject(presentationClone);
                SetObject(presentationSerialized, "template", templateClone);
                SetString(presentationSerialized, "displayName", name);
                presentationSerialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(presentationClone);

                for (var i = 0; index.Catalogs != null && i < index.Catalogs.Count; i++)
                {
                    if (index.IsInCatalog(index.Catalogs[i], sourcePresentation))
                    {
                        SetListMembership(index.Catalogs[i], "presentations", presentationClone, true, out _);
                    }
                }
            }

            AddToSameProviders(index, source, templateClone);
            AssetDatabase.SaveAssets();
            clone = templateClone;
            return true;
        }

        private static bool TryDuplicateRelic(
            RelicDefinition source,
            string id,
            string name,
            out ScriptableObject clone,
            out string error)
        {
            clone = null;
            error = null;
            var sourcePath = AssetDatabase.GetAssetPath(source);
            var folder = string.IsNullOrEmpty(sourcePath) ? RelicsFolder : Path.GetDirectoryName(sourcePath).Replace('\\', '/');
            var path = folder + "/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
            {
                error = "An asset already exists at " + path + ".";
                return false;
            }

            EnsureFolder(folder);
            var relicClone = ScriptableObject.CreateInstance<RelicDefinition>();
            EditorUtility.CopySerialized(source, relicClone);
            AssetDatabase.CreateAsset(relicClone, path);
            var serialized = new SerializedObject(relicClone);
            SetString(serialized, "id", id);
            SetString(serialized, "displayName", name);
            DuplicateEmbeddedEffects(source, serialized, relicClone);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(relicClone);

            CopySameProviders(source, relicClone);
            AssetDatabase.SaveAssets();
            clone = relicClone;
            return true;
        }

        private static bool TryDuplicateEvolution(
            EvolutionDefinition source,
            string id,
            string name,
            out ScriptableObject clone,
            out string error)
        {
            clone = null;
            error = null;
            var sourcePath = AssetDatabase.GetAssetPath(source);
            var folder = string.IsNullOrEmpty(sourcePath) ? EvolutionsFolder : Path.GetDirectoryName(sourcePath).Replace('\\', '/');
            var path = folder + "/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
            {
                error = "An asset already exists at " + path + ".";
                return false;
            }

            EnsureFolder(folder);
            var evolutionClone = ScriptableObject.CreateInstance<EvolutionDefinition>();
            EditorUtility.CopySerialized(source, evolutionClone);
            AssetDatabase.CreateAsset(evolutionClone, path);
            var serialized = new SerializedObject(evolutionClone);
            SetString(serialized, "id", id);
            SetString(serialized, "displayName", name);
            DuplicateEmbeddedEffects(source, serialized, evolutionClone);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(evolutionClone);

            CopySameProviders(source, evolutionClone);
            AssetDatabase.SaveAssets();
            clone = evolutionClone;
            return true;
        }

        private static void DuplicateEmbeddedEffects(
            ScriptableObject source,
            SerializedObject targetSerialized,
            ScriptableObject targetAsset)
        {
            var sourceSerialized = new SerializedObject(source);
            var sourceEffects = sourceSerialized.FindProperty("effects");
            var targetEffects = targetSerialized.FindProperty("effects");
            if (sourceEffects == null || targetEffects == null || !sourceEffects.isArray || !targetEffects.isArray)
            {
                return;
            }

            for (var i = 0; i < sourceEffects.arraySize && i < targetEffects.arraySize; i++)
            {
                var effect = sourceEffects.GetArrayElementAtIndex(i).objectReferenceValue as EffectTemplate;
                if (effect == null || !AssetDatabase.IsSubAsset(effect))
                {
                    continue;
                }

                var copy = ScriptableObject.CreateInstance(effect.GetType());
                copy.name = effect.name;
                EditorUtility.CopySerialized(effect, copy);
                AssetDatabase.AddObjectToAsset(copy, targetAsset);
                targetEffects.GetArrayElementAtIndex(i).objectReferenceValue = copy;
            }
        }

        private static void AddToSameProviders(BoonWorkbenchIndex index, ScriptableObject source, ScriptableObject clone)
        {
            if (index == null)
            {
                return;
            }

            var pools = index.ProvidersFor(source);
            for (var i = 0; i < pools.Count; i++)
            {
                if (index.IsInProvider(pools[i], source))
                {
                    SetListMembership(pools[i].Provider, pools[i].ListProperty, clone, true, out _);
                }
            }
        }

        private static void CopySameProviders(ScriptableObject source, ScriptableObject clone)
        {
            var index = BoonWorkbenchIndex.Load();
            AddToSameProviders(index, source, clone);
        }

        private static BoonPresentation FirstPresentation(BoonWorkbenchIndex index, BoonTemplate template)
        {
            var matches = index.PresentationsFor(template);
            return matches.Count > 0 ? matches[0] : null;
        }

        private static bool ValidateNewName(string name, BoonWorkbenchIndex index, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(name))
            {
                error = "Enter a display name.";
                return false;
            }

            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                error = "The name contains a character that cannot be used in a file name.";
                return false;
            }

            if (name.StartsWith(".", StringComparison.Ordinal) || name.EndsWith(".", StringComparison.Ordinal))
            {
                error = "The name cannot start or end with a dot.";
                return false;
            }

            if (index != null)
            {
                for (var i = 0; i < index.Entries.Count; i++)
                {
                    var entry = index.Entries[i];
                    if (string.Equals(entry.DisplayName, name, StringComparison.OrdinalIgnoreCase))
                    {
                        error = "A Boon named '" + entry.DisplayName + "' already exists.";
                        return false;
                    }
                }
            }

            return true;
        }

        internal static bool SetListMembership(
            ScriptableObject target,
            string listProperty,
            UnityEngine.Object item,
            bool member,
            out string error)
        {
            error = null;
            var serialized = new SerializedObject(target);
            var list = serialized.FindProperty(listProperty);
            if (list == null || !list.isArray)
            {
                error = target.name + " has no list property '" + listProperty + "'.";
                return false;
            }

            var found = -1;
            for (var i = 0; i < list.arraySize; i++)
            {
                if (ReferenceEquals(list.GetArrayElementAtIndex(i).objectReferenceValue, item))
                {
                    found = i;
                    break;
                }
            }

            if (member && found < 0)
            {
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = item;
            }
            else if (!member && found >= 0)
            {
                for (var i = found; i < list.arraySize - 1; i++)
                {
                    list.GetArrayElementAtIndex(i).objectReferenceValue =
                        list.GetArrayElementAtIndex(i + 1).objectReferenceValue;
                }

                list.arraySize--;
            }
            else
            {
                return true;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
            return true;
        }

        internal static void AddToPrimaryCatalog(BoonPresentation presentation)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BoonPresentationCatalog>(CatalogPath);
            if (catalog == null)
            {
                return;
            }

            SetListMembership(catalog, "presentations", presentation, true, out _);
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static string ProviderPathFor(BoonKind kind)
        {
            switch (kind)
            {
                case BoonKind.AbilityUpgrade:
                    return AbilityProviderPath;
                case BoonKind.WeaponUpgrade:
                    return WeaponProviderPath;
                case BoonKind.Relic:
                    return RelicProviderPath;
                case BoonKind.Evolve:
                    return EvolveProviderPath;
                default:
                    return StatProviderPath;
            }
        }

        private static void AddToProvider(string providerPath, string listProperty, UnityEngine.Object item)
        {
            var provider = AssetDatabase.LoadAssetAtPath<ScriptableObject>(providerPath);
            if (provider != null)
            {
                SetListMembership(provider, listProperty, item, true, out _);
            }
        }

        private static void SetDefaultRankBinding(SerializedObject serialized)
        {
            var list = serialized.FindProperty("rankBindings");
            if (list == null || !list.isArray)
            {
                return;
            }

            list.arraySize = 1;
            var binding = list.GetArrayElementAtIndex(0);
            var index = binding.FindPropertyRelative("index");
            if (index != null)
            {
                index.intValue = 0;
            }

            var kind = binding.FindPropertyRelative("kind");
            if (kind != null)
            {
                kind.intValue = (int)CardBindingKind.Rank;
            }

            var format = binding.FindPropertyRelative("format");
            if (format != null)
            {
                format.stringValue = "integer";
            }

            var color = binding.FindPropertyRelative("color");
            if (color != null)
            {
                color.stringValue = string.Empty;
            }
        }

        private static void SetRankValues(SerializedObject serialized, BoonRankMode mode, int rankCap)
        {
            var property = serialized.FindProperty("rankValues");
            if (property == null || !property.isArray)
            {
                return;
            }

            if (mode != BoonRankMode.Absolute || rankCap <= 0)
            {
                property.arraySize = 0;
                return;
            }

            property.arraySize = rankCap;
            for (var i = 0; i < rankCap; i++)
            {
                property.GetArrayElementAtIndex(i).floatValue = (i + 1) * 0.1f;
            }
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
                property.intValue = value;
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

        private static void SetObject(SerializedObject serialized, string name, UnityEngine.Object value)
        {
            var property = serialized.FindProperty(name);
            if (property != null)
            {
                property.objectReferenceValue = value;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor
{
    /// <summary>
    /// One provider asset and the list property it keeps Boon references in.
    /// </summary>
    public sealed class BoonPoolRef
    {
        public ScriptableObject Provider;
        public string ListProperty;
        public Type AcceptedType;
        public string Label;
        public string Description;
    }

    /// <summary>
    /// One Boon asset plus the presentation asset that belongs to it (templates only).
    /// </summary>
    public sealed class BoonWorkbenchEntry
    {
        public IBoon Boon;
        public ScriptableObject Asset;
        public string Path;
        public string Id;
        public string DisplayName;
        public BoonKind Kind;
        public BoonRarity Rarity;
        public BoonPresentation Presentation;
        public IReadOnlyList<BuildTag> Tags;
    }

    /// <summary>
    /// All Boons, presentations, catalogs, and provider pools in the project.
    /// </summary>
    public sealed class BoonWorkbenchIndex
    {
        public readonly List<BoonWorkbenchEntry> Entries = new List<BoonWorkbenchEntry>();
        public readonly List<BoonPresentation> Presentations = new List<BoonPresentation>();
        public readonly List<BoonPresentationCatalog> Catalogs = new List<BoonPresentationCatalog>();
        public readonly List<BoonPoolRef> Providers = new List<BoonPoolRef>();

        public static BoonWorkbenchIndex Load()
        {
            var index = new BoonWorkbenchIndex();

            foreach (var guid in AssetDatabase.FindAssets("t:BoonPresentationCatalog"))
            {
                var catalog = AssetDatabase.LoadAssetAtPath<BoonPresentationCatalog>(
                    AssetDatabase.GUIDToAssetPath(guid));
                if (catalog != null && !index.Catalogs.Contains(catalog))
                {
                    index.Catalogs.Add(catalog);
                }
            }

            foreach (var guid in AssetDatabase.FindAssets("t:BoonPresentation"))
            {
                var presentation = AssetDatabase.LoadAssetAtPath<BoonPresentation>(
                    AssetDatabase.GUIDToAssetPath(guid));
                if (presentation != null && !index.Presentations.Contains(presentation))
                {
                    index.Presentations.Add(presentation);
                }
            }

            index.Presentations.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            index.AddProviders<OfferingPool>("offerings", typeof(BoonTemplate));
            index.AddProviders<StaticBoonProvider>("offerings", typeof(BoonTemplate));
            index.AddProviders<RelicBoonProvider>("relics", typeof(RelicDefinition));
            index.AddProviders<EvolveBoonProvider>("evolutions", typeof(EvolutionDefinition));

            foreach (var guid in AssetDatabase.FindAssets("t:BoonTemplate"))
            {
                var template = AssetDatabase.LoadAssetAtPath<BoonTemplate>(
                    AssetDatabase.GUIDToAssetPath(guid));
                if (template == null)
                {
                    continue;
                }

                index.Entries.Add(index.CreateTemplateEntry(template));
            }

            foreach (var guid in AssetDatabase.FindAssets("t:RelicDefinition"))
            {
                var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(
                    AssetDatabase.GUIDToAssetPath(guid));
                if (relic == null)
                {
                    continue;
                }

                index.Entries.Add(index.CreateEntry(relic));
            }

            foreach (var guid in AssetDatabase.FindAssets("t:EvolutionDefinition"))
            {
                var evolution = AssetDatabase.LoadAssetAtPath<EvolutionDefinition>(
                    AssetDatabase.GUIDToAssetPath(guid));
                if (evolution == null)
                {
                    continue;
                }

                index.Entries.Add(index.CreateEntry(evolution));
            }

            index.Entries.Sort(CompareEntries);
            return index;
        }

        public BoonWorkbenchEntry FindByAsset(ScriptableObject asset)
        {
            if (asset == null)
            {
                return null;
            }

            for (var i = 0; i < this.Entries.Count; i++)
            {
                if (ReferenceEquals(this.Entries[i].Asset, asset))
                {
                    return this.Entries[i];
                }
            }

            return null;
        }

        public List<BoonPresentation> PresentationsFor(BoonTemplate template)
        {
            var matches = new List<BoonPresentation>();
            if (template == null)
            {
                return matches;
            }

            for (var i = 0; i < this.Presentations.Count; i++)
            {
                var presentation = this.Presentations[i];
                if (presentation != null && ReferenceEquals(presentation.Template, template))
                {
                    matches.Add(presentation);
                }
            }

            return matches;
        }

        public bool IsInCatalog(BoonPresentationCatalog catalog, BoonPresentation presentation)
        {
            if (catalog == null || presentation == null)
            {
                return false;
            }

            var list = catalog.Presentations;
            for (var i = 0; i < list.Length; i++)
            {
                if (ReferenceEquals(list[i], presentation))
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsInAnyCatalog(BoonPresentation presentation)
        {
            for (var i = 0; i < this.Catalogs.Count; i++)
            {
                if (this.IsInCatalog(this.Catalogs[i], presentation))
                {
                    return true;
                }
            }

            return false;
        }

        public List<BoonPoolRef> ProvidersFor(ScriptableObject asset)
        {
            var matches = new List<BoonPoolRef>();
            if (asset == null)
            {
                return matches;
            }

            for (var i = 0; i < this.Providers.Count; i++)
            {
                var pool = this.Providers[i];
                if (pool.Provider != null && pool.AcceptedType != null && pool.AcceptedType.IsInstanceOfType(asset))
                {
                    matches.Add(pool);
                }
            }

            return matches;
        }

        public List<ScriptableObject> ReferencesInProvider(BoonPoolRef pool)
        {
            var references = new List<ScriptableObject>();
            if (pool == null || pool.Provider == null)
            {
                return references;
            }

            var serialized = new SerializedObject(pool.Provider);
            var list = serialized.FindProperty(pool.ListProperty);
            if (list == null || !list.isArray)
            {
                return references;
            }

            for (var i = 0; i < list.arraySize; i++)
            {
                var reference = list.GetArrayElementAtIndex(i).objectReferenceValue;
                if (reference is ScriptableObject scriptable)
                {
                    references.Add(scriptable);
                }
            }

            return references;
        }

        public bool IsInProvider(BoonPoolRef pool, ScriptableObject asset)
        {
            if (pool == null || pool.Provider == null || asset == null)
            {
                return false;
            }

            var serialized = new SerializedObject(pool.Provider);
            var list = serialized.FindProperty(pool.ListProperty);
            if (list == null || !list.isArray)
            {
                return false;
            }

            for (var i = 0; i < list.arraySize; i++)
            {
                if (ReferenceEquals(list.GetArrayElementAtIndex(i).objectReferenceValue, asset))
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsInAnyProvider(ScriptableObject asset)
        {
            for (var i = 0; i < this.Providers.Count; i++)
            {
                if (this.IsInProvider(this.Providers[i], asset))
                {
                    return true;
                }
            }

            return false;
        }

        public bool ContainsId(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }

            for (var i = 0; i < this.Entries.Count; i++)
            {
                if (string.Equals(this.Entries[i].Id, id, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private BoonWorkbenchEntry CreateTemplateEntry(BoonTemplate template)
        {
            var presentations = this.PresentationsFor(template);
            var presentation = presentations.Count > 0 ? presentations[0] : null;
            var entry = this.CreateEntry(template);
            entry.Presentation = presentation;
            if (presentation != null)
            {
                entry.DisplayName = presentation.DisplayName;
            }

            return entry;
        }

        private BoonWorkbenchEntry CreateEntry(IBoon boon)
        {
            var asset = (ScriptableObject)boon;
            return new BoonWorkbenchEntry
            {
                Boon = boon,
                Asset = asset,
                Path = AssetDatabase.GetAssetPath(asset),
                Id = BoonIds.Of(boon),
                DisplayName = boon.DisplayName ?? string.Empty,
                Kind = boon.Kind,
                Rarity = boon.Rarity,
                Tags = boon.Tags,
            };
        }

        private void AddProviders<T>(string listProperty, Type acceptedType)
            where T : ScriptableObject
        {
            foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                var provider = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (provider == null)
                {
                    continue;
                }

                this.Providers.Add(new BoonPoolRef
                {
                    Provider = provider,
                    ListProperty = listProperty,
                    AcceptedType = acceptedType,
                    Label = provider.name,
                    Description = ReadProviderDescription(provider),
                });
            }
        }

        public static string ReadProviderDescription(ScriptableObject provider)
        {
            if (provider == null)
            {
                return string.Empty;
            }

            var serialized = new SerializedObject(provider);
            var property = serialized.FindProperty("description");
            return property != null ? property.stringValue ?? string.Empty : string.Empty;
        }

        private static int CompareEntries(BoonWorkbenchEntry left, BoonWorkbenchEntry right)
        {
            var byName = string.Compare(left.DisplayName, right.DisplayName, StringComparison.OrdinalIgnoreCase);
            return byName != 0
                ? byName
                : string.CompareOrdinal(left.Asset != null ? left.Asset.name : string.Empty,
                    right.Asset != null ? right.Asset.name : string.Empty);
        }
    }
}

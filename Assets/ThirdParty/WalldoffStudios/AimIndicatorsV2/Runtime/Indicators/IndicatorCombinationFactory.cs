using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Optional asset lookup hook for combinations. The default implementation uses
    /// Resources paths. Project-specific tooling can use this hook for Addressables,
    /// bundles, GUID maps, or another loading policy without editor APIs in runtime.
    /// </summary>
    public interface IIndicatorCombinationAssetResolver
    {
        Texture2D ResolveTexture(IndicatorAssetReference reference);
        Material ResolveMaterial(IndicatorAssetReference reference);
    }

    /// <summary>
    /// Optional resolver policy. A custom authoring resolver can prefer persistent
    /// Unity assets over an embedded player snapshot. Runtime resolvers normally leave
    /// embedded data authoritative.
    /// </summary>
    public interface IIndicatorCombinationAssetResolutionPolicy
    {
        bool PreferResolvedTexture { get; }
    }

    /// <summary>Default player-safe asset resolver.</summary>
    public sealed class ResourcesIndicatorCombinationAssetResolver :
        IIndicatorCombinationAssetResolver
    {
        public Texture2D ResolveTexture(IndicatorAssetReference reference)
        {
            if (reference == null || string.IsNullOrWhiteSpace(reference.resourcesPath))
                return null;
            return Resources.Load<Texture2D>(reference.resourcesPath);
        }

        public Material ResolveMaterial(IndicatorAssetReference reference)
        {
            if (reference == null || string.IsNullOrWhiteSpace(reference.resourcesPath))
                return null;
            return Resources.Load<Material>(reference.resourcesPath);
        }
    }

    /// <summary>
    /// Recreates complete indicator combinations from config objects, assets, JSON,
    /// or TextAssets. All returned indicators are initialized and immediately usable.
    /// </summary>
    public static class IndicatorCombinationFactory
    {
        private static readonly IIndicatorCombinationAssetResolver DefaultResolver =
            new ResourcesIndicatorCombinationAssetResolver();

        public static IndicatorCombinationInstance Create(
            Transform parent,
            IndicatorCombinationConfig configuration,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            if (configuration == null)
                throw new ArgumentNullException(nameof(configuration));

            configuration.Normalize();
            IndicatorCombinationValidationResult validation = configuration.Validate();
            if (validation.IsValid == false)
            {
                throw new ArgumentException(
                    "Cannot create indicator combination:\n" + validation.GetMessage(),
                    nameof(configuration));
            }

            resolver = resolver ?? DefaultResolver;
            var rootObject = new GameObject(configuration.name);
            rootObject.SetActive(false);
            rootObject.transform.SetParent(parent, false);
            IndicatorCombinationInstance instance =
                rootObject.AddComponent<IndicatorCombinationInstance>();
            instance.InitializeRuntime(configuration.name);

            try
            {
                var created = new Dictionary<string, IndicatorBase>();
                var anchors = new Dictionary<string, IndicatorEndPointAnchor>();
                var remaining = new List<IndicatorNodeConfig>(configuration.indicators);

                while (remaining.Count > 0)
                {
                    bool madeProgress = false;
                    for (int i = remaining.Count - 1; i >= 0; i--)
                    {
                        IndicatorNodeConfig node = remaining[i];
                        if (CanCreate(node, created) == false) continue;

                        Transform indicatorParent = ResolveParent(
                            rootObject.transform,
                            node,
                            created,
                            anchors,
                            instance);
                        Texture2D texture = ResolveTexture(node, resolver, instance);
                        Material material = ResolveMaterial(node, resolver);
                        IndicatorOptions options = node.settings.ToOptions(texture, material);
                        options.Name = node.name;
                        options.Is2D = node.is2D;
                        options.LocalPosition = node.localPosition;
                        options.LocalRotation = node.localRotation;
                        options.LocalScale = node.localScale;

                        IIndicator createdIndicator = IndicatorFactory.CreateIndicator(
                            indicatorParent,
                            node.type,
                            options);
                        if (createdIndicator is IndicatorBase component == false ||
                            component == null)
                        {
                            throw new InvalidOperationException(
                                "Indicator combinations require factory results derived " +
                                $"from {nameof(IndicatorBase)}. The active factory returned " +
                                $"{createdIndicator?.GetType().FullName ?? "null"}.");
                        }

                        ApplyPostCreationSettings(node, component);
                        created.Add(node.id, component);
                        instance.AddSpawnedIndicator(node.id, component);
                        remaining.RemoveAt(i);
                        madeProgress = true;
                    }

                    if (madeProgress == false)
                    {
                        throw new InvalidOperationException(
                            "The combination hierarchy could not be created. Check for " +
                            "missing parents or attachment cycles.");
                    }
                }

                // Apply the authored initial aim before visibility/active states so
                // trajectory endpoints and every attached child start in the exact
                // exported pose on the first rendered frame.
                instance.UpdateAim(Vector2.up * configuration.initialAimAmount);

                // Set renderer requests before applying active states. This also works
                // for children under an inactive source indicator.
                for (int i = 0; i < configuration.indicators.Count; i++)
                {
                    IndicatorNodeConfig node = configuration.indicators[i];
                    IndicatorBase indicator = created[node.id];
                    indicator.ToggleAim(node.visibleOnSpawn);
                    indicator.SetFillAmount(node.initialFillAmount);
                }
                for (int i = 0; i < configuration.indicators.Count; i++)
                {
                    IndicatorNodeConfig node = configuration.indicators[i];
                    created[node.id].gameObject.SetActive(node.active);
                }

                instance.RefreshAttachments();
                rootObject.SetActive(true);
                instance.RefreshAttachments();
                return instance;
            }
            catch
            {
                DestroyObject(rootObject);
                throw;
            }
        }

        public static IndicatorCombinationInstance Create(
            Transform parent,
            IndicatorCombinationAsset asset,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            return Create(parent, asset.Configuration, resolver);
        }

        public static IndicatorCombinationInstance Create(
            Transform parent,
            TextAsset jsonAsset,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            if (jsonAsset == null) throw new ArgumentNullException(nameof(jsonAsset));
            return CreateFromJson(parent, jsonAsset.text, resolver);
        }

        public static IndicatorCombinationInstance CreateFromJson(
            Transform parent,
            string json,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            return Create(parent, IndicatorCombinationConfig.FromJson(json), resolver);
        }

        private static void ApplyPostCreationSettings(
            IndicatorNodeConfig node,
            IndicatorBase indicator)
        {
            if (node.type != IndicatorType.PARABOLIC) return;

            Vector3 position = indicator.Settings.EndPointTarget.localPosition;
            position.x = node.settings.parabolicEndPointOffset.x;
            position.y = node.settings.parabolicEndPointOffset.y;
            indicator.Settings.EndPointTarget.localPosition = position;
            indicator.OnValuesUpdated();
        }

        private static bool CanCreate(
            IndicatorNodeConfig node,
            Dictionary<string, IndicatorBase> created)
        {
            return node.attachmentPoint == IndicatorAttachmentPoint.COMBINATION_ROOT ||
                   (string.IsNullOrWhiteSpace(node.parentId) == false &&
                    created.ContainsKey(node.parentId));
        }

        private static Transform ResolveParent(
            Transform combinationRoot,
            IndicatorNodeConfig node,
            Dictionary<string, IndicatorBase> created,
            Dictionary<string, IndicatorEndPointAnchor> anchors,
            IndicatorCombinationInstance instance)
        {
            if (node.attachmentPoint == IndicatorAttachmentPoint.COMBINATION_ROOT)
                return combinationRoot;

            IndicatorBase source = created[node.parentId];
            if (node.attachmentPoint == IndicatorAttachmentPoint.INDICATOR_ORIGIN)
                return source.transform;

            string anchorKey = node.parentId + ":" + node.alignWithEndDirection;
            if (anchors.TryGetValue(anchorKey, out IndicatorEndPointAnchor anchor))
                return anchor.transform;

            var anchorObject = new GameObject(
                node.alignWithEndDirection
                    ? "End Point (Aligned)"
                    : "End Point");
            anchorObject.transform.SetParent(source.transform, false);
            anchor = anchorObject.AddComponent<IndicatorEndPointAnchor>();
            anchor.Configure(source, node.alignWithEndDirection);
            anchors.Add(anchorKey, anchor);
            instance.AddEndPointAnchor(anchor);
            return anchor.transform;
        }

        private static Texture2D ResolveTexture(
            IndicatorNodeConfig node,
            IIndicatorCombinationAssetResolver resolver,
            IndicatorCombinationInstance instance)
        {
            IndicatorAssetReference reference = node.texture;
            if (reference == null || reference.IsEmpty) return null;

            bool preferResolved =
                resolver is IIndicatorCombinationAssetResolutionPolicy policy &&
                policy.PreferResolvedTexture;
            if (preferResolved)
            {
                Texture2D preferred = resolver.ResolveTexture(reference);
                if (preferred != null) return preferred;
            }

            // Embedded artwork is an exact export-time snapshot, so it normally takes
            // precedence over a Resources asset that may have changed since export.
            if (string.IsNullOrWhiteSpace(reference.embeddedPngBase64) == false)
            {
                try
                {
                    byte[] bytes = Convert.FromBase64String(reference.embeddedPngBase64);
                    var embedded = new Texture2D(
                        2,
                        2,
                        TextureFormat.RGBA32,
                        reference.textureMipMaps)
                    {
                        name = string.IsNullOrWhiteSpace(reference.displayName)
                            ? node.name + " Texture"
                            : reference.displayName,
                        wrapMode = reference.textureWrapMode,
                        filterMode = reference.textureFilterMode,
                        anisoLevel = Mathf.Max(0, reference.textureAnisoLevel),
                    };
                    if (ImageConversion.LoadImage(embedded, bytes, false) == false)
                    {
                        DestroyObject(embedded);
                        throw new InvalidOperationException("PNG data could not be decoded.");
                    }
                    instance.AddOwnedRuntimeAsset(embedded);
                    return embedded;
                }
                catch (Exception exception)
                {
                    throw new InvalidOperationException(
                        $"Embedded texture for '{node.name}' is invalid.",
                        exception);
                }
            }

            Texture2D texture = preferResolved == false
                ? resolver?.ResolveTexture(reference)
                : null;
            if (texture != null) return texture;

            throw new InvalidOperationException(
                $"Texture '{reference.displayName}' for '{node.name}' could not be " +
                "resolved. Put it in a Resources folder, populate embedded PNG data, " +
                "or supply an IIndicatorCombinationAssetResolver.");
        }

        private static Material ResolveMaterial(
            IndicatorNodeConfig node,
            IIndicatorCombinationAssetResolver resolver)
        {
            IndicatorAssetReference reference = node.material;
            if (reference == null || reference.IsEmpty) return null;

            Material material = resolver?.ResolveMaterial(reference);
            if (material != null) return material;

            throw new InvalidOperationException(
                $"Material '{reference.displayName}' for '{node.name}' could not be " +
                "resolved. Custom runtime materials must be under a Resources folder " +
                "or supplied by an IIndicatorCombinationAssetResolver.");
        }

        private static void DestroyObject(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying)
                Object.Destroy(value);
            else
                Object.DestroyImmediate(value);
        }
    }

    /// <summary>Convenience spawning syntax for transforms and GameObjects.</summary>
    public static class IndicatorCombinationFactoryExtensions
    {
        public static IndicatorCombinationInstance CreateIndicatorCombination(
            this Transform parent,
            IndicatorCombinationConfig configuration,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            return IndicatorCombinationFactory.Create(parent, configuration, resolver);
        }

        public static IndicatorCombinationInstance CreateIndicatorCombination(
            this Transform parent,
            IndicatorCombinationAsset asset,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            return IndicatorCombinationFactory.Create(parent, asset, resolver);
        }

        public static IndicatorCombinationInstance CreateIndicatorCombinationFromJson(
            this Transform parent,
            string json,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            return IndicatorCombinationFactory.CreateFromJson(parent, json, resolver);
        }

        public static IndicatorCombinationInstance CreateIndicatorCombination(
            this GameObject parent,
            IndicatorCombinationConfig configuration,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            return IndicatorCombinationFactory.Create(
                parent.transform,
                configuration,
                resolver);
        }
    }
}

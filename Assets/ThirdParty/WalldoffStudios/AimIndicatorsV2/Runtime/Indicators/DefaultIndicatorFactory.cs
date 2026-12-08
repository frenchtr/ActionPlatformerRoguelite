using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Default runtime factory. It creates a self-contained indicator GameObject,
    /// applies only the supplied overrides, initializes it immediately, and parents
    /// it directly under the requested transform. No IndicatorController is required.
    /// </summary>
    public class DefaultIndicatorFactory : IIndicatorFactory
    {
        private readonly IIndicatorMaterialProvider materialProvider;

        public DefaultIndicatorFactory()
            : this(new DefaultIndicatorMaterialProvider())
        {
        }

        public DefaultIndicatorFactory(IIndicatorMaterialProvider materialProvider)
        {
            this.materialProvider = materialProvider ??
                throw new ArgumentNullException(nameof(materialProvider));
        }

        public IIndicator CreateIndicator(
            Transform parent,
            IndicatorType type,
            IndicatorOptions options)
        {
            Type componentType;
            switch (type)
            {
                case IndicatorType.CONE:
                    componentType = typeof(ConeIndicator);
                    break;
                case IndicatorType.LINE:
                    componentType = typeof(LineIndicator);
                    break;
                case IndicatorType.LINE_BOUNCE:
                    componentType = typeof(LineBounceIndicator);
                    break;
                case IndicatorType.PARABOLIC:
                    componentType = typeof(ParabolicIndicator);
                    break;
                case IndicatorType.TARGET:
                    componentType = typeof(TargetIndicator);
                    break;
                case IndicatorType.CURVED:
                    componentType = typeof(CurvedIndicator);
                    break;
                case IndicatorType.CUSTOM:
                    componentType = typeof(CustomIndicator);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }

            return CreateIndicatorInternal(parent, type, componentType, options);
        }

        public TIndicator CreateIndicator<TIndicator>(
            Transform parent,
            IndicatorOptions options)
            where TIndicator : IndicatorBase
        {
            Type componentType = typeof(TIndicator);
            IndicatorType type = GetIndicatorType(componentType);
            return (TIndicator)CreateIndicatorInternal(parent, type, componentType, options);
        }

        /// <summary>
        /// Override this method when a custom factory maps additional subclasses to
        /// one of the built-in indicator categories.
        /// </summary>
        protected virtual IndicatorType GetIndicatorType(Type componentType)
        {
            if (typeof(ConeIndicator).IsAssignableFrom(componentType)) return IndicatorType.CONE;
            if (typeof(LineBounceIndicator).IsAssignableFrom(componentType)) return IndicatorType.LINE_BOUNCE;
            if (typeof(LineIndicator).IsAssignableFrom(componentType)) return IndicatorType.LINE;
            if (typeof(ParabolicIndicator).IsAssignableFrom(componentType)) return IndicatorType.PARABOLIC;
            if (typeof(TargetIndicator).IsAssignableFrom(componentType)) return IndicatorType.TARGET;
            if (typeof(CurvedIndicator).IsAssignableFrom(componentType)) return IndicatorType.CURVED;
            return IndicatorType.CUSTOM;
        }

        protected virtual IndicatorBase CreateIndicatorInternal(
            Transform parent,
            IndicatorType type,
            Type componentType,
            IndicatorOptions options)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            if (componentType == null) throw new ArgumentNullException(nameof(componentType));
            if (typeof(IndicatorBase).IsAssignableFrom(componentType) == false)
            {
                throw new ArgumentException(
                    $"{componentType.FullName} must derive from {nameof(IndicatorBase)}.",
                    nameof(componentType));
            }

            string objectName = string.IsNullOrWhiteSpace(options.Name)
                ? GetDefaultName(type, componentType)
                : options.Name;

            GameObject indicatorObject = new GameObject(objectName);
            indicatorObject.SetActive(false);

            try
            {
                Transform indicatorTransform = indicatorObject.transform;
                indicatorTransform.SetParent(parent, false);
                indicatorTransform.localPosition = options.LocalPosition ?? Vector3.zero;
                indicatorTransform.localRotation = options.LocalRotation ?? Quaternion.identity;
                indicatorTransform.localScale = options.LocalScale ?? Vector3.one;

                MeshFilter meshFilter = indicatorObject.AddComponent<MeshFilter>();
                MeshRenderer renderer = indicatorObject.AddComponent<MeshRenderer>();
                IndicatorSettings settings = indicatorObject.AddComponent<IndicatorSettings>();
                if (meshFilter == null || renderer == null || settings == null)
                {
                    throw new InvalidOperationException(
                        "Unity failed to create one or more required indicator components.");
                }

                settings.IndicatorType = type;
                settings.Apply(options);
                bool is2D = options.Is2D ?? false;
                IndicatorDecalUtility.ValidateConfiguration(type, settings.UseDecal, is2D);

                if (type == IndicatorType.PARABOLIC && settings.EndPointTarget == null)
                {
                    settings.CreateDefaultEndPointTarget();
                }

                IndicatorType? defaultMaterialType =
                    GetDefaultMaterialType(type, componentType);
                Material material = ResolveMaterial(
                    defaultMaterialType,
                    settings.UseDecal,
                    options.Material);
                if (material == null &&
                    (defaultMaterialType.HasValue || settings.UseDecal))
                {
                    throw new InvalidOperationException(
                        $"No {(settings.UseDecal ? "decal" : "mesh")} material could be " +
                        $"resolved for {type}. Supply one through IndicatorOptions.Material.");
                }

                bool isDecalMaterial =
                    IndicatorDecalUtility.IsDecalMaterial(material);
                if (settings.UseDecal && isDecalMaterial == false)
                {
                    throw new ArgumentException(
                        $"Material '{material.name}' is not a URP decal material. " +
                        "Use the package decal material or a Shader Graph whose target is Decal.",
                        nameof(options));
                }
                if (settings.UseDecal == false && isDecalMaterial)
                {
                    throw new ArgumentException(
                        $"Material '{material.name}' is a URP decal material and cannot " +
                        "be used by the mesh backend.",
                        nameof(options));
                }

                // The renderer is also the staging location from which IndicatorBase
                // picks up the selected material. Decal mode disables it immediately.
                renderer.sharedMaterial = material;
                renderer.enabled = settings.UseDecal == false;

                var indicator = (IndicatorBase)indicatorObject.AddComponent(componentType);
                if (indicator == null)
                {
                    throw new InvalidOperationException(
                        $"Unity failed to create the requested {componentType.Name} component.");
                }

                indicator.InjectDependencies(settings, renderer, meshFilter);
                indicator.Is2D = is2D;
                indicator.Initialize();

                indicatorObject.SetActive(true);
                return indicator;
            }
            catch
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(indicatorObject);
                }
                else
                {
                    Object.DestroyImmediate(indicatorObject);
                }

                throw;
            }
        }

        /// <summary>
        /// Selects a package material category without taking CUSTOM away from
        /// third-party IndicatorBase subclasses. The built-in CustomIndicator uses
        /// the line artwork/shader because it renders a sampled ribbon.
        /// </summary>
        protected virtual IndicatorType? GetDefaultMaterialType(
            IndicatorType type,
            Type componentType)
        {
            if (type != IndicatorType.CUSTOM) return type;
            return typeof(CustomIndicator).IsAssignableFrom(componentType)
                ? IndicatorType.LINE
                : (IndicatorType?)null;
        }

        private Material ResolveMaterial(
            IndicatorType? materialType,
            bool useDecal,
            Material overrideMaterial)
        {
            if (overrideMaterial != null) return overrideMaterial;
            if (materialType.HasValue == false) return null;

            if (useDecal)
            {
                if (materialProvider is IIndicatorDecalMaterialProvider decalMaterialProvider)
                {
                    return decalMaterialProvider.GetDecalMaterial(materialType.Value);
                }

                throw new InvalidOperationException(
                    $"The configured {nameof(IIndicatorMaterialProvider)} does not implement " +
                    $"{nameof(IIndicatorDecalMaterialProvider)}. Supply a valid decal material " +
                    "through IndicatorOptions.Material or extend the provider.");
            }

            return materialProvider.GetMaterial(materialType.Value);
        }

        private static string GetDefaultName(IndicatorType type, Type componentType)
        {
            bool isThirdPartyCustom = type == IndicatorType.CUSTOM &&
                                      typeof(CustomIndicator).IsAssignableFrom(
                                          componentType) == false;
            return isThirdPartyCustom
                ? componentType.Name
                : IndicatorNodeConfig.GetDefaultName(type);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Loads the package's shared default mesh and URP decal materials. A
    /// shader-created fallback is retained for projects that deliberately remove
    /// the packaged material assets.
    /// </summary>
    public sealed class DefaultIndicatorMaterialProvider :
        IIndicatorMaterialProvider,
        IIndicatorDecalMaterialProvider
    {
        private const string ResourcePrefix = "AimIndicatorsV2/Materials/";
        private const string DecalShaderName = IndicatorDecalUtility.DefaultDecalShaderName;

        private static readonly IReadOnlyDictionary<IndicatorType, string> ResourceNames =
            new Dictionary<IndicatorType, string>
            {
                { IndicatorType.CONE, "ConeIndicator" },
                { IndicatorType.LINE, "LineIndicator" },
                { IndicatorType.LINE_BOUNCE, "LineIndicator" },
                { IndicatorType.PARABOLIC, "ParabolicIndicator" },
                { IndicatorType.TARGET, "TargetIndicator" },
                { IndicatorType.CURVED, "CurvedIndicator" },
                { IndicatorType.CUSTOM, "LineIndicator" },
            };

        private static readonly IReadOnlyDictionary<IndicatorType, string> DecalResourceNames =
            new Dictionary<IndicatorType, string>
            {
                { IndicatorType.CONE, "DecalConeIndicator" },
                { IndicatorType.LINE, "DecalLineIndicator" },
                { IndicatorType.LINE_BOUNCE, "DecalLineIndicator" },
                { IndicatorType.PARABOLIC, "DecalParabolicIndicator" },
                { IndicatorType.TARGET, "DecalTargetIndicator" },
                { IndicatorType.CURVED, "DecalCurvedIndicator" },
                { IndicatorType.CUSTOM, "DecalLineIndicator" },
            };

        private static readonly IReadOnlyDictionary<IndicatorType, string> ShaderNames =
            new Dictionary<IndicatorType, string>
            {
                { IndicatorType.CONE, "WalldoffStudios/AimIndicatorsV2/ConeIndicator" },
                { IndicatorType.LINE, "WalldoffStudios/AimIndicatorsV2/LineIndicator" },
                { IndicatorType.LINE_BOUNCE, "WalldoffStudios/AimIndicatorsV2/LineIndicator" },
                { IndicatorType.PARABOLIC, "WalldoffStudios/AimIndicatorsV2/ParabolicIndicator" },
                { IndicatorType.TARGET, "WalldoffStudios/AimIndicatorsV2/TargetIndicator" },
                { IndicatorType.CURVED, "WalldoffStudios/AimIndicatorsV2/CurvedIndicator" },
                { IndicatorType.CUSTOM, "WalldoffStudios/AimIndicatorsV2/LineIndicator" },
            };

        private readonly Dictionary<IndicatorType, Material> generatedMaterials =
            new Dictionary<IndicatorType, Material>();
        private readonly Dictionary<IndicatorType, Material> generatedDecalMaterials =
            new Dictionary<IndicatorType, Material>();

        public Material GetMaterial(IndicatorType type)
        {
            if (ResourceNames.TryGetValue(type, out string resourceName) == false)
                throw new ArgumentOutOfRangeException(nameof(type), type, null);

            Material material = Resources.Load<Material>(ResourcePrefix + resourceName);
            if (material != null) return material;

            if (generatedMaterials.TryGetValue(type, out material))
            {
                if (material == null)
                {
                    throw new MissingReferenceException(
                        $"The generated default material for {type} was destroyed externally.");
                }
                return material;
            }

            if (ShaderNames.TryGetValue(type, out string shaderName) == false)
                throw new ArgumentOutOfRangeException(nameof(type), type, null);

            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new InvalidOperationException(
                    $"Could not find the default shader '{shaderName}' for {type}. " +
                    "Supply IndicatorOptions.Material or keep the package default materials.");
            }

            material = CreateRuntimeMaterial(shader, $"{type} Indicator (Runtime Default)");
            generatedMaterials[type] = material;
            return material;
        }

        public Material GetDecalMaterial(IndicatorType type)
        {
            if (DecalResourceNames.TryGetValue(type, out string resourceName) == false)
                throw new ArgumentOutOfRangeException(nameof(type), type, null);

            Material material = Resources.Load<Material>(ResourcePrefix + resourceName);
            if (material != null) return material;

            if (generatedDecalMaterials.TryGetValue(type, out material))
            {
                if (material == null)
                {
                    throw new MissingReferenceException(
                        $"The generated default decal material for {type} was destroyed externally.");
                }
                return material;
            }

            Shader shader = Shader.Find(DecalShaderName);
            if (shader == null)
            {
                throw new InvalidOperationException(
                    $"Could not find the default URP decal shader '{DecalShaderName}'. " +
                    "Keep AimIndicatorDecal.shadergraph in the package or supply a valid " +
                    "decal material through IndicatorOptions.Material.");
            }

            material = CreateRuntimeMaterial(
                shader,
                $"{type} Decal Indicator (Runtime Default)");
            material.SetFloat("_IndicatorType", GetDecalShape(type));
            generatedDecalMaterials[type] = material;
            return material;
        }

        private static Material CreateRuntimeMaterial(Shader shader, string name)
        {
            return new Material(shader)
            {
                name = name,
                hideFlags = HideFlags.HideAndDontSave,
                enableInstancing = true,
            };
        }

        private static float GetDecalShape(IndicatorType type)
        {
            switch (type)
            {
                case IndicatorType.CONE:
                    return 0.0f;
                case IndicatorType.LINE:
                case IndicatorType.LINE_BOUNCE:
                case IndicatorType.CUSTOM:
                    return 1.0f;
                case IndicatorType.TARGET:
                    return 2.0f;
                case IndicatorType.CURVED:
                    return 3.0f;
                case IndicatorType.PARABOLIC:
                    return 4.0f;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }
    }
}

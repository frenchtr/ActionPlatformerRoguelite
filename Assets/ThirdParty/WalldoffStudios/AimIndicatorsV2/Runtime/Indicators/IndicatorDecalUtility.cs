using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>Shared validation helpers for the URP decal render backend.</summary>
    public static class IndicatorDecalUtility
    {
        public const string DBufferProjectorPass = "DBufferProjector";
        public const string ForwardEmissiveProjectorPass = "DecalProjectorForwardEmissive";
        public const string ScreenSpaceProjectorPass = "DecalScreenSpaceProjector";
        public const string GBufferProjectorPass = "DecalGBufferProjector";
        public const string DefaultDecalShaderName =
            "WalldoffStudios/AimIndicatorsV2/AimIndicatorDecal";

        public static bool SupportsDecals(IndicatorType type)
        {
            switch (type)
            {
                case IndicatorType.CONE:
                case IndicatorType.LINE:
                case IndicatorType.LINE_BOUNCE:
                case IndicatorType.PARABOLIC:
                case IndicatorType.TARGET:
                case IndicatorType.CURVED:
                case IndicatorType.CUSTOM:
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsDecalMaterial(Material material)
        {
            if (material == null || material.shader == null) return false;

            // In batch mode with a null graphics device Unity exposes only Shader
            // Graph's fallback subshader, so FindPass returns -1 even for valid
            // decals. The packaged shader is known-valid and must remain usable in
            // headless tests/server builds.
            if (material.shader.name == DefaultDecalShaderName) return true;

            return material.FindPass(DBufferProjectorPass) >= 0 ||
                   material.FindPass(ForwardEmissiveProjectorPass) >= 0 ||
                   material.FindPass(ScreenSpaceProjectorPass) >= 0 ||
                   material.FindPass(GBufferProjectorPass) >= 0;
        }

        /// <summary>
        /// Returns true when at least one renderer in the active URP asset has an
        /// enabled Decal Renderer Feature. Cameras can still select a different
        /// unconfigured renderer, so the editor setup command configures all of them.
        /// </summary>
        public static bool HasActiveDecalRendererFeature()
        {
            var pipelineAsset = GraphicsSettings.currentRenderPipeline as
                UniversalRenderPipelineAsset;
            if (pipelineAsset == null)
            {
                pipelineAsset = GraphicsSettings.defaultRenderPipeline as
                    UniversalRenderPipelineAsset;
            }
            if (pipelineAsset == null) return false;

            ReadOnlySpan<ScriptableRendererData> rendererData =
                pipelineAsset.rendererDataList;
            for (int rendererIndex = 0; rendererIndex < rendererData.Length; rendererIndex++)
            {
                ScriptableRendererData renderer = rendererData[rendererIndex];
                if (renderer == null) continue;

                for (int featureIndex = 0;
                     featureIndex < renderer.rendererFeatures.Count;
                     featureIndex++)
                {
                    if (renderer.rendererFeatures[featureIndex] is DecalRendererFeature feature &&
                        feature.isActive)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        internal static void ValidateConfiguration(
            IndicatorType type,
            bool useDecal,
            bool is2D)
        {
            if (useDecal == false) return;

            if (SupportsDecals(type) == false)
            {
                throw new System.ArgumentOutOfRangeException(
                    nameof(type),
                    type,
                    "Unknown indicator type cannot use the decal backend.");
            }

            if (is2D)
            {
                throw new System.NotSupportedException(
                    "URP DecalProjector indicators are 3D-only. " +
                    "Set Is2D to false or leave UseDecal disabled.");
            }
        }
    }
}

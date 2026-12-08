using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WalldoffStudios.AimIndicatorsV2.Editor
{
    /// <summary>
    /// Adds and configures URP's Decal Renderer Feature without relying on private
    /// URP editor APIs. Rendering-layer filtering is enabled so walkable receivers
    /// can reject projection onto obstacle tops. DBuffer/Albedo is the quality
    /// default: decals are composed with opaque receiver lighting instead of being
    /// drawn as a post-opaque overlay.
    /// Screen Space remains an explicit fallback for tile-based mobile GPUs where a
    /// depth-normal prepass costs more than the visual trade-off.
    /// </summary>
    public static class IndicatorDecalUrpSetup
    {
        private const int DBufferTechnique = 1;
        private const int ScreenSpaceTechnique = 2;
        private const int AlbedoSurfaceData = 0;
        private const float DefaultMaxDrawDistance = 1000.0f;

        [MenuItem(IndicatorAssetSetup.SetupMenuRoot +
                  "Configure URP Decals (DBuffer Quality)", false, 20)]
        public static void ConfigureProjectRenderers()
        {
            ConfigureProjectRenderers(DBufferTechnique, "DBuffer/Albedo");
        }

        [MenuItem(IndicatorAssetSetup.SetupMenuRoot +
                  "Configure URP Decals (Screen Space Mobile Fallback)", false, 21)]
        public static void ConfigureProjectRenderersScreenSpaceFallback()
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "Use Screen Space decal fallback?",
                "Screen Space avoids DBuffer's depth-normal prepass on many mobile " +
                "GPUs, but renders after opaque geometry and can look more like an " +
                "overlay. Use DBuffer for the intended lit indicator quality.",
                "Use Screen Space",
                "Cancel");
            if (confirmed)
                ConfigureProjectRenderers(ScreenSpaceTechnique, "Screen Space fallback");
        }

        public static bool HasConfiguredRenderer()
        {
            var pipeline = (QualitySettings.renderPipeline != null
                ? QualitySettings.renderPipeline
                : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            return HasConfiguredRenderer(pipeline);
        }

        internal static bool HasConfiguredRenderer(UniversalRenderPipelineAsset pipeline)
        {
            if (pipeline == null) return false;
            bool foundUniversalRenderer = false;
            foreach (ScriptableRendererData data in pipeline.rendererDataList)
            {
                var rendererData = data as UniversalRendererData;
                if (rendererData == null) continue;
                foundUniversalRenderer = true;
                DecalRendererFeature feature = FindDecalFeature(rendererData);
                if (feature == null || feature.isActive == false ||
                    UsesRenderingLayerFiltering(feature) == false) return false;
            }
            return foundUniversalRenderer;
        }

        private static void ConfigureProjectRenderers(int technique, string techniqueName)
        {
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure Aim Indicator Decals");
            int configured = 0;
            string[] rendererGuids = AssetDatabase.FindAssets(
                "t:UniversalRendererData",
                new[] { "Assets" });
            for (int i = 0; i < rendererGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(rendererGuids[i]);
                UniversalRendererData rendererData =
                    AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
                if (rendererData == null) continue;

                ConfigureRenderer(rendererData, technique);
                configured++;
            }

            AssetDatabase.SaveAssets();
            Undo.CollapseUndoOperations(undoGroup);
            Debug.Log(
                configured > 0
                    ? $"Aim Indicators V2 configured {techniqueName} decals on " +
                      $"{configured} URP renderer asset(s)."
                    : "Aim Indicators V2 did not find a UniversalRendererData asset. " +
                      "URP's 2D Renderer does not support DecalProjector.");
        }

        private static void ConfigureRenderer(
            UniversalRendererData rendererData,
            int technique)
        {
            Undo.RegisterCompleteObjectUndo(rendererData, "Configure Aim Indicator Decals");
            DecalRendererFeature feature = FindDecalFeature(rendererData);
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<DecalRendererFeature>();
                feature.name = "Aim Indicators Decals";
                feature.hideFlags |= HideFlags.HideInHierarchy;
                Undo.RegisterCreatedObjectUndo(feature, "Add Aim Indicator Decals");

                if (EditorUtility.IsPersistent(rendererData))
                    AssetDatabase.AddObjectToAsset(feature, rendererData);

                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(
                    feature,
                    out _,
                    out long localId);

                var rendererObject = new SerializedObject(rendererData);
                rendererObject.Update();
                SerializedProperty features =
                    rendererObject.FindProperty("m_RendererFeatures");
                SerializedProperty featureMap =
                    rendererObject.FindProperty("m_RendererFeatureMap");

                int index = features.arraySize;
                features.arraySize++;
                features.GetArrayElementAtIndex(index).objectReferenceValue = feature;
                featureMap.arraySize = features.arraySize;
                featureMap.GetArrayElementAtIndex(index).longValue = localId;
                rendererObject.ApplyModifiedPropertiesWithoutUndo();
            }

            Undo.RegisterCompleteObjectUndo(feature, "Configure Aim Indicator Decals");
            feature.SetActive(true);
            var featureObject = new SerializedObject(feature);
            featureObject.Update();
            SerializedProperty settings = featureObject.FindProperty("m_Settings");
            settings.FindPropertyRelative("technique").intValue = technique;
            settings.FindPropertyRelative("maxDrawDistance").floatValue =
                DefaultMaxDrawDistance;
            settings.FindPropertyRelative("decalLayers").boolValue = true;

            SerializedProperty dBuffer =
                settings.FindPropertyRelative("dBufferSettings");
            if (dBuffer != null)
            {
                SerializedProperty surfaceData =
                    dBuffer.FindPropertyRelative("surfaceData");
                if (surfaceData != null) surfaceData.intValue = AlbedoSurfaceData;
            }

            SerializedProperty screenSpace =
                settings.FindPropertyRelative("screenSpaceSettings");
            if (screenSpace != null)
            {
                SerializedProperty normalBlend =
                    screenSpace.FindPropertyRelative("normalBlend");
                if (normalBlend != null) normalBlend.intValue = 0;
            }

            featureObject.ApplyModifiedPropertiesWithoutUndo();
            feature.Create();
            rendererData.SetDirty();
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(rendererData);
        }

        private static bool UsesRenderingLayerFiltering(DecalRendererFeature feature)
        {
            var featureObject = new SerializedObject(feature);
            SerializedProperty settings = featureObject.FindProperty("m_Settings");
            SerializedProperty decalLayers =
                settings?.FindPropertyRelative("decalLayers");
            return decalLayers != null && decalLayers.boolValue;
        }

        private static DecalRendererFeature FindDecalFeature(
            UniversalRendererData rendererData)
        {
            for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
            {
                if (rendererData.rendererFeatures[i] is DecalRendererFeature feature)
                    return feature;
            }

            return null;
        }
    }
}

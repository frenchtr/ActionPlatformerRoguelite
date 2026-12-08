using System;
using UnityEditor;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Editor
{
    [CustomEditor(typeof(IndicatorSettings))]
    [CanEditMultipleObjects]
    public partial class IndicatorSettingsEditor : UnityEditor.Editor
    {
        private IndicatorSettings indicatorSettings;
        private IndicatorBase indicator;

        private SerializedProperty alwaysDisplayIndicator;
        private SerializedProperty useDecal;
        private SerializedProperty decalRenderingLayerMask;
        private SerializedProperty decalProjectionDepth;
        private SerializedProperty decalDrawDistance;
        private SerializedProperty decalFadeStart;
        private SerializedProperty decalAngleFadeStart;
        private SerializedProperty decalAngleFadeEnd;
        private SerializedProperty endPointTarget;
        private SerializedProperty mainTex;
        private SerializedProperty range;
        private SerializedProperty edgePadding;
        private SerializedProperty radialSize;
        private SerializedProperty fov;
        private SerializedProperty fovLerpSpeed;
        private SerializedProperty hitLerpSpeed;
        private SerializedProperty raycasts;
        private SerializedProperty timeBetweenRaycasts;
        private SerializedProperty minDistanceForUpdate;
        private SerializedProperty lerpTime;
        private SerializedProperty obstacleMask;
        private SerializedProperty useHitDetection;
        private SerializedProperty followSurface;
        private SerializedProperty surfaceMask;
        private SerializedProperty surfaceProbeDistance;
        private SerializedProperty surfaceSampleDistance;
        private SerializedProperty surfaceRayOffset;
        private SerializedProperty drawDebug;
        private SerializedProperty height;
        private SerializedProperty adaptiveHeight;
        private SerializedProperty heightPerDistance;
        private SerializedProperty minHeight;
        private SerializedProperty maxHeight;
        private SerializedProperty parabolicPoints;
        private SerializedProperty textureTiling;
        private SerializedProperty extendToGround;
        private SerializedProperty groundMask;
        private SerializedProperty groundProbeDistance;
        private SerializedProperty maxTotalRange;
        private SerializedProperty groundCheckResolution;
        private SerializedProperty arcDegrees;
        private SerializedProperty curveDirection;
        private SerializedProperty ovalness;
        private SerializedProperty thickness;
        private SerializedProperty curvedPoints;
        private SerializedProperty curvedHitResolution;
        private SerializedProperty splineForwardCurve;
        private SerializedProperty splineLateralCurve;
        private SerializedProperty splineHeightCurve;
        private SerializedProperty splineLateralScale;
        private SerializedProperty splineHeightScale;
        private SerializedProperty splinePoints;
        private SerializedProperty splineHitResolution;
        private SerializedProperty splineDecalResolution;
        private SerializedProperty meshWidth;
        private SerializedProperty maxBounces;
        private SerializedProperty distortion;
        private SerializedProperty offset;
        private SerializedProperty brightness;
        private SerializedProperty mainColor;
        private SerializedProperty useFillEffect;
        private SerializedProperty fillColor;
        private SerializedProperty fillSpeed;

        private readonly Color inspectorBackground = new Color(0.07f, 0.16f, 0.2f);


        private void OnEnable()
        {
            indicatorSettings = target as IndicatorSettings;
            indicator = indicatorSettings != null
                ? indicatorSettings.GetComponent<IndicatorBase>() : null;
            Undo.undoRedoPerformed += OnUndoRedo;
            alwaysDisplayIndicator = serializedObject.FindProperty("alwaysDisplayIndicator");
            useDecal = serializedObject.FindProperty("useDecal");
            decalRenderingLayerMask = serializedObject.FindProperty(
                "decalRenderingLayerMask");
            decalProjectionDepth = serializedObject.FindProperty("decalProjectionDepth");
            decalDrawDistance = serializedObject.FindProperty("decalDrawDistance");
            decalFadeStart = serializedObject.FindProperty("decalFadeStart");
            decalAngleFadeStart = serializedObject.FindProperty("decalAngleFadeStart");
            decalAngleFadeEnd = serializedObject.FindProperty("decalAngleFadeEnd");
            endPointTarget = serializedObject.FindProperty("endPointTarget");
            mainTex = serializedObject.FindProperty("mainTex");
            range = serializedObject.FindProperty("range");
            edgePadding = serializedObject.FindProperty("edgePadding");
            radialSize = serializedObject.FindProperty("radialSize");
            fov = serializedObject.FindProperty("fov");
            fovLerpSpeed = serializedObject.FindProperty("fovLerpSpeed");
            hitLerpSpeed = serializedObject.FindProperty("hitLerpSpeed");
            raycasts = serializedObject.FindProperty("raycasts");
            timeBetweenRaycasts = serializedObject.FindProperty("timeBetweenRaycasts");
            minDistanceForUpdate = serializedObject.FindProperty("minDistanceForUpdate");
            lerpTime = serializedObject.FindProperty("lerpTime");
            obstacleMask = serializedObject.FindProperty("obstacleMask");
            useHitDetection = serializedObject.FindProperty("useHitDetection");
            followSurface = serializedObject.FindProperty("followSurface");
            surfaceMask = serializedObject.FindProperty("surfaceMask");
            surfaceProbeDistance = serializedObject.FindProperty("surfaceProbeDistance");
            surfaceSampleDistance = serializedObject.FindProperty("surfaceSampleDistance");
            surfaceRayOffset = serializedObject.FindProperty("surfaceRayOffset");
            drawDebug = serializedObject.FindProperty("drawDebug");
            height = serializedObject.FindProperty("height");
            adaptiveHeight = serializedObject.FindProperty("adaptiveHeight");
            heightPerDistance = serializedObject.FindProperty("heightPerDistance");
            minHeight = serializedObject.FindProperty("minHeight");
            maxHeight = serializedObject.FindProperty("maxHeight");
            parabolicPoints = serializedObject.FindProperty("parabolicPoints");
            textureTiling = serializedObject.FindProperty("textureTiling");
            extendToGround = serializedObject.FindProperty("extendToGround");
            groundMask = serializedObject.FindProperty("groundMask");
            groundProbeDistance = serializedObject.FindProperty("groundProbeDistance");
            maxTotalRange = serializedObject.FindProperty("maxTotalRange");
            groundCheckResolution = serializedObject.FindProperty("groundCheckResolution");
            arcDegrees = serializedObject.FindProperty("arcDegrees");
            curveDirection = serializedObject.FindProperty("curveDirection");
            ovalness = serializedObject.FindProperty("ovalness");
            thickness = serializedObject.FindProperty("thickness");
            curvedPoints = serializedObject.FindProperty("curvedPoints");
            curvedHitResolution = serializedObject.FindProperty("curvedHitResolution");
            splineForwardCurve = serializedObject.FindProperty("splineForwardCurve");
            splineLateralCurve = serializedObject.FindProperty("splineLateralCurve");
            splineHeightCurve = serializedObject.FindProperty("splineHeightCurve");
            splineLateralScale = serializedObject.FindProperty("splineLateralScale");
            splineHeightScale = serializedObject.FindProperty("splineHeightScale");
            splinePoints = serializedObject.FindProperty("splinePoints");
            splineHitResolution = serializedObject.FindProperty("splineHitResolution");
            splineDecalResolution = serializedObject.FindProperty("splineDecalResolution");
            meshWidth = serializedObject.FindProperty("meshWidth");
            maxBounces = serializedObject.FindProperty("maxBounces");
            distortion = serializedObject.FindProperty("distortion");
            offset = serializedObject.FindProperty("offset");
            brightness = serializedObject.FindProperty("brightness");
            mainColor = serializedObject.FindProperty("mainColor");
            useFillEffect = serializedObject.FindProperty("useFillEffect");
            fillColor = serializedObject.FindProperty("fillColor");
            fillSpeed = serializedObject.FindProperty("fillSpeed");
        }

        private void OnDisable() => Undo.undoRedoPerformed -= OnUndoRedo;

        public override bool RequiresConstantRepaint() => Application.isPlaying;

        private void OnUndoRedo()
        {
            serializedObject.Update();
            currentPerformanceEstimate = null;
            RefreshRuntimeTargets();
            Repaint();
        }

        internal void RefreshRuntimeTargets()
        {
            if (Application.isPlaying == false) return;
            foreach (UnityEngine.Object selected in targets)
            {
                var selectedSettings = selected as IndicatorSettings;
                if (selectedSettings == null) continue;
                IndicatorBase selectedIndicator = selectedSettings.GetComponent<IndicatorBase>();
                if (selectedIndicator == null) continue;
                if (selectedIndicator.IsInitialized == false)
                {
                    selectedIndicator.InjectDependencies(selectedSettings,
                        selectedSettings.GetComponent<MeshRenderer>(),
                        selectedSettings.GetComponent<MeshFilter>());
                    selectedIndicator.Initialize();
                }
                selectedIndicator.OnValuesUpdated();
            }
        }

        public override void OnInspectorGUI()
        {
            indicatorSettings = target as IndicatorSettings;
            if (indicatorSettings == null) return;
            if (indicator == null) indicator = indicatorSettings.gameObject.GetComponent<IndicatorBase>();

            serializedObject.Update();
            if (serializedObject.FindProperty("IndicatorType").hasMultipleDifferentValues)
            {
                EditorGUILayout.HelpBox(
                    "Select indicators of the same type to edit their settings together.",
                    MessageType.Info);
                return;
            }

            var screenRect = GUILayoutUtility.GetRect(1, 1);
            var vertRect = EditorGUILayout.BeginVertical();
            EditorGUI.DrawRect(new Rect(screenRect.x - 18, screenRect.y - 4, screenRect.width + 25, vertRect.height + 25), inspectorBackground);
            EditorGUI.BeginChangeCheck();

            DrawPerformanceLegend();
            DrawDecalSettings();

            switch (indicatorSettings.IndicatorType)
            {
                case IndicatorType.CONE:
                    DrawConeSettings();
                    break;
                case IndicatorType.LINE:
                    DrawLineSettings();
                    break;
                case IndicatorType.LINE_BOUNCE:
                    DrawLineSettings(true);
                    break;
                case IndicatorType.PARABOLIC:
                    DrawParabolicSettings();
                    break;
                case IndicatorType.TARGET:
                    DrawTargetSettings();
                    break;
                case IndicatorType.CURVED:
                    DrawCurvedSettings();
                    break;
                case IndicatorType.CUSTOM:
                    DrawCustomSettings();
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

            DrawPerformanceSummary();

            if (EditorGUI.EndChangeCheck() == true)
            {
                serializedObject.ApplyModifiedProperties();
                currentPerformanceEstimate = null;
                RefreshRuntimeTargets();
                Repaint();
            }
            EditorGUILayout.EndVertical();
        }
    }
}

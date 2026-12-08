using UnityEditor;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Editor
{
    public partial class IndicatorSettingsEditor
    {
        private void DrawTargetSettings()
        {
            EditorGUILayout.Space(1);
            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawProperty(
                    alwaysDisplayIndicator,
                    "Always display indicator",
                    "Keep the indicator visible when aiming stops.",
                    GetAlwaysDisplayHint());
                DrawProperty(
                    mainTex,
                    "Texture",
                    "Artwork sampled by the indicator shader.",
                    GetTextureHint());
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.Space(1);

            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawSlider(
                    radialSize,
                    1.0f,
                    100.0f,
                    "Radial size",
                    "World-space diameter of the target.",
                    GetFootprintHint(
                        "The target always has four mesh vertices or one projector. A larger size can shade more pixels, especially for decals."));
                DrawSlider(
                    lerpTime,
                    0.01f,
                    1.0f,
                    "Lerp time",
                    "Interpolation factor used after Radial Size changes; lower values animate more smoothly and for longer.",
                    Low(
                        "Only a four-vertex/property update runs while size is changing. Very low values keep that lightweight coroutine alive longer but do not add draw calls.",
                        PerformanceTuningDirection.Raise,
                        "Raise Lerp Time toward 1 if immediate/faster size changes are acceptable; the tiny update coroutine then finishes in fewer frames."));
                EditorGUILayout.Space(2);
            }

            DrawColorSettings();
            DrawFillSettings();
        }

        private void DrawCustomSettings()
        {
            EditorGUILayout.HelpBox(
                "Each curve uses normalized time (0-1) and Unity's cubic Hermite key tangents. " +
                "Forward is scaled by Range; lateral and height use their own scales.",
                MessageType.Info);

            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawProperty(
                    alwaysDisplayIndicator,
                    "Always display indicator",
                    "Keep the indicator visible when aiming stops.",
                    GetAlwaysDisplayHint());
                DrawProperty(
                    mainTex,
                    "Texture",
                    "Artwork sampled by the indicator shader.",
                    GetTextureHint());
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.Space(1);
            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawProperty(
                    splineForwardCurve,
                    "Forward curve",
                    "Normalized forward displacement; a 0-to-1 line produces a normal ranged indicator.",
                    GetSplineCurveHint(splineForwardCurve));
                DrawProperty(
                    splineLateralCurve,
                    "Lateral curve",
                    "Normalized side-to-side bend; negative values bend left and positive values bend right.",
                    GetSplineCurveHint(splineLateralCurve));
                DrawProperty(
                    splineHeightCurve,
                    "Height curve",
                    "Normalized vertical bend for 3D paths; ignored in 2D.",
                    GetSplineCurveHint(splineHeightCurve));
                DrawSlider(
                    range,
                    0.1f,
                    200.0f,
                    "Forward range",
                    "World-space scale of the forward curve.",
                    GetRangeHint());
                DrawSlider(
                    splineLateralScale,
                    0.0f,
                    100.0f,
                    "Lateral scale",
                    "World-space scale of the lateral curve.",
                    GetFootprintHint(
                        "Scaling changes footprint and possible pixel coverage, but not sample, query, vertex, or draw-call counts."));
                DrawSlider(
                    splineHeightScale,
                    0.0f,
                    100.0f,
                    "Height scale",
                    "World-space scale of the 3D height curve.",
                    GetFootprintHint(
                        "Scaling can increase bounds and screen coverage but does not add path samples or physics queries; it is ignored in 2D."));
                DrawSlider(
                    meshWidth,
                    0.1f,
                    20.0f,
                    "Width",
                    "World-space width of the spline ribbon or each decal segment.",
                    GetFootprintHint(
                        "Width does not add samples, but wider transparent/decal coverage can increase pixel overdraw."));
                DrawIntSlider(
                    splinePoints,
                    4,
                    400,
                    "Visual detail",
                    "Sampled ribbon points; independent from collision accuracy.",
                    GetVisualPointHint(
                        splinePoints,
                        "Every path refresh evaluates this many curve samples. Mesh mode also updates two vertices per point; decal mode still samples them for path length."));
                DrawSlider(
                    textureTiling,
                    0.0f,
                    2.0f,
                    "Texture tiling",
                    "Texture repeats per sampled world unit of spline length.",
                    Minimal(
                        "Changes one shader scale value and does not alter visual detail, collision detail, texture resolution, or draw calls."));
                if (useDecal.boolValue)
                {
                    DrawIntSlider(
                        splineDecalResolution,
                        1,
                        128,
                        "Decal detail",
                        "Maximum pooled projector segments used to approximate the spline footprint.",
                        GetSplineDecalHint());
                }
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.Space(1);
            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawProperty(
                    useHitDetection,
                    "Use hit detection",
                    "Stop the spline at its first collision in path traversal order.",
                    GetHitDetectionHint());
                if (useHitDetection.boolValue)
                {
                    DrawIntSlider(
                        splineHitResolution,
                        1,
                        512,
                        "Raycast detail",
                        "Exact number of centerline segment physics queries per solve.",
                        GetCollisionResolutionHint(
                            splineHitResolution,
                            "Higher values catch smaller obstacles and sharper bends, while curve evaluation and physics-query cost rise directly with this count."));
                    DrawSlider(
                        timeBetweenRaycasts,
                        0.0f,
                        2.0f,
                        "Time between raycasts",
                        "Delay between collision solves.",
                        GetCollisionIntervalHint());
                    DrawProperty(
                        obstacleMask,
                        "Obstacle mask",
                        "Physics layers that can block the spline.",
                        GetPhysicsMaskHint(obstacleMask, true));
                    DrawSurfaceFollowingSettings();
                    DrawSlider(
                        offset,
                        0.0f,
                        5.0f,
                        "Hit setback",
                        "Distance along the sampled spline to stop before the exact collision.",
                        Minimal(
                            "Uses existing sampled distances and does not add physics queries, vertices, projectors, or draw calls."));
                    DrawProperty(
                        drawDebug,
                        "Draw debug",
                        "Visualize every sampled spline query in the Scene view.",
                        GetDebugHint());
                }
                EditorGUILayout.Space(2);
            }

            DrawColorSettings();
            DrawFillSettings();
        }

        private void DrawDecalSettings()
        {
            EditorGUILayout.Space(1);
            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                bool has2DTarget = false;
                foreach (UnityEngine.Object selected in targets)
                {
                    var selectedSettings = selected as IndicatorSettings;
                    if (selectedSettings != null &&
                        selectedSettings.TryGetComponent(out IndicatorBase selectedIndicator) &&
                        selectedIndicator.Is2D) has2DTarget = true;
                }
                using (new EditorGUI.DisabledScope(has2DTarget && useDecal.boolValue == false))
                {
                    DrawProperty(
                        useDecal,
                        "Use terrain decal",
                        "Render with URP DecalProjector components so the indicator follows uneven receiving geometry. Available in 3D only.",
                        GetDecalBackendHint());
                }

                if (useDecal.boolValue)
                {
                    DrawProperty(
                        decalRenderingLayerMask,
                        "Receiver rendering layers",
                        "Only Renderers sharing one of these URP rendering layers receive the indicator. Keep receiver bits off obstacle Renderers to avoid projection onto their tops.",
                        Low(
                            "A selective mask can reduce how much scene geometry is considered as a receiver. A broad mask may increase decal processing and overdraw in dense scenes.",
                            PerformanceTuningDirection.Narrow,
                            "Keep only rendering-layer bits used by intended terrain/ground receivers. Remove those bits from obstacles and unrelated Renderers."));
                    DrawProperty(
                        decalProjectionDepth,
                        "Projection depth",
                        "Total vertical projection volume centered around the indicator origin.",
                        GetDecalProjectionHint());
                    DrawProperty(
                        decalDrawDistance,
                        "Draw distance",
                        "Maximum camera distance at which the projector is rendered.",
                        GetDecalDrawDistanceHint());
                    DrawSlider(
                        decalFadeStart,
                        0.0f,
                        1.0f,
                        "Fade start",
                        "Normalized fraction of Draw Distance where fading starts.",
                        Minimal(
                            "Changes the fade curve only. Projector count and culling distance stay the same, so it is not a meaningful optimization control."));
                    DrawSlider(
                        decalAngleFadeStart,
                        0.0f,
                        180.0f,
                        "Angle fade start",
                        "Receiver angle at which steep faces begin fading.",
                        Low(
                            "Angle rejection can reduce visible overdraw on steep geometry, but the projector and shader pass still exist.",
                            PerformanceTuningDirection.Lower,
                            "Lower Angle Fade Start to begin rejecting steep receiver faces sooner, but tune Projection Depth, Draw Distance, and projector count first for larger savings."));
                    DrawSlider(
                        decalAngleFadeEnd,
                        decalAngleFadeStart.floatValue,
                        180.0f,
                        "Angle fade end",
                        "Receiver angle at which steep faces are fully faded; raise toward 180 only to project intentionally onto walls.",
                        Low(
                            "A lower end angle can reduce visible projected coverage on side faces. It does not reduce projector count or collision work.",
                            PerformanceTuningDirection.Lower,
                            "Lower Angle Fade End so steep faces become fully transparent sooner. Keep it above Angle Fade Start and prioritize projector count/distance for larger gains."));

                    if (indicator != null && indicator.Is2D)
                    {
                        EditorGUILayout.HelpBox(
                            "URP DecalProjector is 3D-only. Disable Is2D before enabling this backend.",
                            MessageType.Error);
                    }

                    if (IndicatorDecalUrpSetup.HasConfiguredRenderer() == false)
                    {
                        EditorGUILayout.HelpBox(
                            "The active quality pipeline is missing decal support or receiver-layer filtering on a Universal Renderer. Configure every URP renderer used by decal indicators.",
                            MessageType.Warning);
                    }

                    if (GUILayout.Button(new GUIContent(
                            "Configure URP Decals (DBuffer Quality)",
                            "Configures the required URP renderer feature with the recommended DBuffer/Albedo mode. This project setup action has no per-indicator runtime cost.")))
                    {
                        IndicatorDecalUrpSetup.ConfigureProjectRenderers();
                    }
                }

                EditorGUILayout.Space(2);
            }
            EditorGUILayout.Space(1);
        }

        private void DrawColorSettings()
        {
            EditorGUILayout.Space(1);

            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawSlider(
                    brightness,
                    0.0f,
                    2.0f,
                    "Brightness",
                    "Multiplier applied to indicator brightness.",
                    Minimal(
                        "Changes a material value only. The shader executes the same operations regardless of the numeric brightness."));
                DrawProperty(
                    mainColor,
                    "Main color",
                    "Primary tint of the indicator.",
                    Minimal(
                        "Changes a material value only and does not affect geometry, physics, projector count, or shader complexity."));
                EditorGUILayout.Space(2);
            }
        }

        private void DrawFillSettings()
        {
            EditorGUILayout.Space(1);

            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawProperty(
                    useFillEffect,
                    "Enable fill effect?",
                    "Allow AnimateFillAmount to animate the shader fill value.",
                    useFillEffect.boolValue
                        ? Low(
                            "While a fill animation is active, one small coroutine writes a material value each frame. It stops when the fill completes.",
                            PerformanceTuningDirection.Disable,
                            "Turn the fill effect off if it is not visible or needed. Otherwise this is a small, temporary cost and higher-impact physics/decal settings should be tuned first.")
                        : Minimal(
                            "Disabled, so fill animation calls return without starting a coroutine."));
                if (useFillEffect.boolValue)
                {
                    DrawProperty(
                        fillColor,
                        "Fill color",
                        "Tint used by the animated fill.",
                        Minimal(
                            "Changes a material value only; it does not add geometry, physics work, or draw calls."));
                    DrawSlider(
                        fillSpeed,
                        0.1f,
                        5.0f,
                        "Fill speed",
                        "Rate at which an invoked fill animation completes.",
                        Minimal(
                            "The per-frame work is constant and tiny. Higher speeds finish the coroutine sooner; this does not affect normal rendering when no fill animation is running.",
                            PerformanceTuningDirection.Raise,
                            "Raise Fill Speed if a shorter animation is acceptable; it finishes the tiny coroutine sooner. Usually optimize physics or decals first."));
                }
                EditorGUILayout.Space(2);
            }
            EditorGUILayout.Space(1);
        }
    }
}

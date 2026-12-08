using System;
using UnityEditor;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Editor
{
    public partial class IndicatorSettingsEditor
    {
        private enum PerformanceTuningDirection
        {
            None,
            Lower,
            Raise,
            Disable,
            Narrow,
            UseMesh,
            Simplify,
        }

        private readonly struct PerformanceHint
        {
            public readonly IndicatorPerformanceLevel Level;
            public readonly string Reason;
            public readonly PerformanceTuningDirection TuningDirection;
            public readonly string Recommendation;

            public PerformanceHint(
                IndicatorPerformanceLevel level,
                string reason,
                PerformanceTuningDirection tuningDirection =
                    PerformanceTuningDirection.None,
                string recommendation = null)
            {
                Level = level;
                Reason = reason;
                TuningDirection = tuningDirection;
                Recommendation = string.IsNullOrEmpty(recommendation)
                    ? "No performance-driven adjustment is recommended; set this for the intended look or behavior."
                    : recommendation;
            }
        }

        private GUIStyle performanceBadgeStyle;
        private GUIStyle performanceHeaderStyle;
        private GUIStyle performanceDetailStyle;
        private IndicatorPerformanceEstimate currentPerformanceEstimate;
        private IndicatorPerformanceProfile currentPerformanceProfile;

        private void DrawProperty(
            SerializedProperty property,
            string label,
            string description,
            PerformanceHint hint)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(
                    property,
                    CreatePerformanceContent(label, description, hint));
                DrawPerformanceBadge(hint, property.hasMultipleDifferentValues);
            }
        }

        private void DrawSlider(
            SerializedProperty property,
            float minimum,
            float maximum,
            string label,
            string description,
            PerformanceHint hint)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.Slider(
                    property,
                    minimum,
                    maximum,
                    CreatePerformanceContent(label, description, hint));
                DrawPerformanceBadge(hint, property.hasMultipleDifferentValues);
            }
        }

        private void DrawIntSlider(
            SerializedProperty property,
            int minimum,
            int maximum,
            string label,
            string description,
            PerformanceHint hint)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.IntSlider(
                    property,
                    minimum,
                    maximum,
                    CreatePerformanceContent(label, description, hint));
                DrawPerformanceBadge(hint, property.hasMultipleDifferentValues);
            }
        }

        private static GUIContent CreatePerformanceContent(
            string label,
            string description,
            PerformanceHint hint)
        {
            string performance =
                $"Performance ({GetLevelName(hint.Level)}): {hint.Reason}";
            string tuning = hint.TuningDirection ==
                            PerformanceTuningDirection.None
                ? "Performance tuning: " + hint.Recommendation
                : $"How to lower cost ({GetTuningInstruction(hint.TuningDirection)}): {hint.Recommendation}";
            string tooltip = string.IsNullOrEmpty(description)
                ? performance + "\n\n" + tuning
                : description + "\n\n" + performance + "\n\n" + tuning;
            return new GUIContent(label, tooltip);
        }

        private void DrawPerformanceLegend()
        {
            EnsurePerformanceStyles();
            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(
                        new GUIContent(
                            "PERFORMANCE",
                            "Relative cost markers for the current value of each setting."),
                        performanceHeaderStyle,
                        GUILayout.Width(88.0f));
                    GUILayout.FlexibleSpace();
                    DrawPerformanceBadge(
                        Minimal("No meaningful recurring cost."),
                        false,
                        30.0f);
                    DrawPerformanceBadge(
                        Low("Small or scene-dependent cost."),
                        false,
                        30.0f);
                    DrawPerformanceBadge(
                        Moderate("A setting worth checking when many indicators are active."),
                        false,
                        34.0f);
                    DrawPerformanceBadge(
                        High("Likely to be a meaningful CPU, physics, or rendering cost."),
                        false,
                        38.0f);
                    DrawPerformanceBadge(
                        VeryHigh("Potentially dominant; profile and reduce it where possible."),
                        false,
                        46.0f);
                }

                EditorGUILayout.LabelField(
                    "Badge = current cost + best tuning direction: ↓ lower, ↑ raise, × disable, ◁ narrow/filter, M use mesh, S simplify, — no useful performance change.",
                    performanceDetailStyle);
                EditorGUILayout.LabelField(
                    "Hover any setting label or badge for a concrete optimization instruction.",
                    performanceDetailStyle);
            }
        }

        private void DrawPerformanceSummary()
        {
            IndicatorPerformanceEstimate estimate = GetCurrentPerformanceEstimate();

            EditorGUILayout.Space(4.0f);
            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EnsurePerformanceStyles();
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(
                        new GUIContent(
                            "ESTIMATED INDICATOR LOAD",
                            "Relative package-side cost for one active indicator using the settings currently shown."),
                        performanceHeaderStyle);
                    GUILayout.FlexibleSpace();
                    DrawPerformanceBadge(
                        new PerformanceHint(
                            estimate.OverallLevel,
                            $"Combined relative score: {estimate.OverallScore:0}/100.",
                            PerformanceTuningDirection.Lower,
                            "Apply the highest-priority recommendations listed below."),
                        false,
                        70.0f);
                }

                EditorGUILayout.LabelField(
                    "Relative estimate for one active/visible indicator",
                    performanceDetailStyle);
                DrawPerformanceBar(
                    "CPU",
                    estimate.CpuScore,
                    estimate.CpuLevel,
                    "Path evaluation, smoothing, uploads, coroutines, and projector updates.");
                DrawPerformanceBar(
                    "Physics",
                    estimate.PhysicsScore,
                    estimate.PhysicsLevel,
                    "Physics-query count and configured solve frequency. Flat 3D RaycastCommand batches receive a batching discount in this estimate.");
                DrawPerformanceBar(
                    "Rendering",
                    estimate.RenderingScore,
                    estimate.RenderingLevel,
                    "Mesh detail or projector count, configured decal volume/distance, and approximate footprint.");

                EditorGUILayout.Space(4.0f);
                EditorGUILayout.LabelField(
                    "BEST WAYS TO LOWER COST",
                    performanceHeaderStyle);
                int displayedRecommendationCount = Mathf.Min(
                    5,
                    estimate.Recommendations.Count);
                for (int recommendationIndex = 0;
                     recommendationIndex < displayedRecommendationCount;
                     recommendationIndex++)
                {
                    EditorGUILayout.LabelField(
                        "• " + estimate.Recommendations[recommendationIndex],
                        performanceDetailStyle);
                }

                EditorGUILayout.Space(4.0f);
                EditorGUILayout.LabelField("WHY THIS SCORE", performanceHeaderStyle);
                int displayedDriverCount = Mathf.Min(3, estimate.Drivers.Count);
                for (int driverIndex = 0;
                     driverIndex < displayedDriverCount;
                     driverIndex++)
                {
                    EditorGUILayout.LabelField(
                        "• " + estimate.Drivers[driverIndex],
                        performanceDetailStyle);
                }

                if (serializedObject.isEditingMultipleObjects)
                {
                    EditorGUILayout.HelpBox(
                        "Multiple objects are selected. The summary uses Unity's representative shown values; fields that differ are marked MIXED.",
                        MessageType.Info);
                }

                EditorGUILayout.HelpBox(
                    "This is a relative guide, not measured frame time. Camera coverage, receiver overdraw, collider complexity, target hardware, and the number of visible indicators can change the result. Confirm important scenes with the Unity Profiler and Frame Debugger.",
                    MessageType.Info);
            }
        }

        private void DrawPerformanceBar(
            string label,
            float score,
            IndicatorPerformanceLevel level,
            string tooltip)
        {
            Rect row = EditorGUILayout.GetControlRect(false, 17.0f);
            Rect labelRect = new Rect(row.x, row.y, 72.0f, row.height);
            Rect barRect = new Rect(
                labelRect.xMax + 3.0f,
                row.y + 1.0f,
                Mathf.Max(1.0f, row.width - labelRect.width - 3.0f),
                row.height - 2.0f);

            GUI.Label(labelRect, new GUIContent(label, tooltip));
            EditorGUI.DrawRect(
                barRect,
                EditorGUIUtility.isProSkin
                    ? new Color(0.12f, 0.12f, 0.12f, 0.8f)
                    : new Color(0.72f, 0.72f, 0.72f, 0.8f));
            Rect fillRect = barRect;
            fillRect.width *= Mathf.Clamp01(score / 100.0f);
            EditorGUI.DrawRect(fillRect, GetLevelColor(level));
            GUI.Label(
                barRect,
                new GUIContent(
                    $"{GetLevelName(level)}  {score:0}/100",
                    tooltip),
                performanceBadgeStyle);
        }

        private void DrawPerformanceBadge(
            PerformanceHint hint,
            bool mixed,
            float width = 58.0f)
        {
            EnsurePerformanceStyles();
            Rect rect = GUILayoutUtility.GetRect(
                width,
                17.0f,
                GUILayout.Width(width),
                GUILayout.Height(17.0f));
            string text = mixed
                ? "MIXED"
                : GetShortLevelName(hint.Level) + " " +
                  GetTuningToken(hint.TuningDirection);
            string tuning = hint.TuningDirection ==
                            PerformanceTuningDirection.None
                ? "Performance tuning: " + hint.Recommendation
                : $"How to lower cost ({GetTuningInstruction(hint.TuningDirection)}): {hint.Recommendation}";
            string tooltip = mixed
                ? "Selected objects use different values. Their performance impact may differ.\n\n" +
                  hint.Reason + "\n\n" + tuning
                : $"{GetLevelName(hint.Level)} performance impact\n{hint.Reason}\n\n{tuning}";
            EditorGUI.DrawRect(
                rect,
                mixed
                    ? new Color(0.22f, 0.42f, 0.62f, 0.95f)
                    : GetLevelColor(hint.Level));
            GUI.Label(rect, new GUIContent(text, tooltip), performanceBadgeStyle);
        }

        private void EnsurePerformanceStyles()
        {
            if (performanceBadgeStyle == null)
            {
                performanceBadgeStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    clipping = TextClipping.Clip,
                    fontStyle = FontStyle.Bold,
                    fontSize = 8,
                    padding = new RectOffset(1, 1, 0, 0),
                };
                performanceBadgeStyle.normal.textColor = Color.white;
                performanceBadgeStyle.hover.textColor = Color.white;
                performanceBadgeStyle.active.textColor = Color.white;
                performanceBadgeStyle.focused.textColor = Color.white;
            }

            if (performanceHeaderStyle == null)
            {
                performanceHeaderStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    fontSize = 10,
                };
            }

            if (performanceDetailStyle == null)
            {
                performanceDetailStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    wordWrap = true,
                };
            }
        }

        private IndicatorPerformanceEstimate GetCurrentPerformanceEstimate()
        {
            IndicatorPerformanceProfile profile = BuildPerformanceProfile();
            if (currentPerformanceEstimate == null ||
                currentPerformanceProfile.Equals(profile) == false)
            {
                currentPerformanceProfile = profile;
                currentPerformanceEstimate =
                    IndicatorPerformanceEstimator.Estimate(profile);
            }
            return currentPerformanceEstimate;
        }

        private IndicatorPerformanceProfile BuildPerformanceProfile()
        {
            IndicatorType type = indicatorSettings != null
                ? indicatorSettings.IndicatorType
                : IndicatorType.CONE;
            bool is2D = indicator != null && indicator.Is2D;
            return new IndicatorPerformanceProfile
            {
                IndicatorType = type,
                Is2D = is2D,
                AlwaysDisplay = alwaysDisplayIndicator.boolValue,
                UseDecal = useDecal.boolValue,
                UseHitDetection = useHitDetection.boolValue,
                FollowSurface = useHitDetection.boolValue &&
                                followSurface.boolValue &&
                                surfaceMask.intValue != 0 &&
                                is2D == false,
                DrawDebug = drawDebug.boolValue,
                ExtendToGround = extendToGround.boolValue,
                HasGroundMask = groundMask.intValue != 0,
                Range = range.floatValue,
                Width = type == IndicatorType.CURVED
                    ? thickness.floatValue
                    : meshWidth.floatValue,
                RadialSize = radialSize.floatValue,
                FieldOfView = fov.floatValue,
                ArcDegrees = arcDegrees.floatValue,
                Ovalness = ovalness.floatValue,
                TimeBetweenRaycasts = timeBetweenRaycasts.floatValue,
                SurfaceSampleDistance = surfaceSampleDistance.floatValue,
                DecalProjectionDepth = decalProjectionDepth.floatValue,
                DecalDrawDistance = decalDrawDistance.floatValue,
                Raycasts = raycasts.intValue,
                MaxBounces = maxBounces.intValue,
                ParabolicPoints = parabolicPoints.intValue,
                GroundCheckResolution = groundCheckResolution.intValue,
                CurvedPoints = curvedPoints.intValue,
                CurvedHitResolution = curvedHitResolution.intValue,
                SplinePoints = splinePoints.intValue,
                SplineHitResolution = splineHitResolution.intValue,
                SplineDecalResolution = splineDecalResolution.intValue,
            };
        }

        private static IndicatorPerformanceLevel MaxLevel(
            IndicatorPerformanceLevel left,
            IndicatorPerformanceLevel right)
        {
            return left >= right ? left : right;
        }

        private static string GetTuningToken(
            PerformanceTuningDirection tuningDirection)
        {
            switch (tuningDirection)
            {
                case PerformanceTuningDirection.None:
                    return "—";
                case PerformanceTuningDirection.Lower:
                    return "↓";
                case PerformanceTuningDirection.Raise:
                    return "↑";
                case PerformanceTuningDirection.Disable:
                    return "×";
                case PerformanceTuningDirection.Narrow:
                    return "◁";
                case PerformanceTuningDirection.UseMesh:
                    return "M";
                case PerformanceTuningDirection.Simplify:
                    return "S";
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(tuningDirection),
                        tuningDirection,
                        null);
            }
        }

        private static string GetTuningInstruction(
            PerformanceTuningDirection tuningDirection)
        {
            switch (tuningDirection)
            {
                case PerformanceTuningDirection.None:
                    return "no performance change needed";
                case PerformanceTuningDirection.Lower:
                    return "↓ LOWER THIS VALUE";
                case PerformanceTuningDirection.Raise:
                    return "↑ RAISE THIS VALUE";
                case PerformanceTuningDirection.Disable:
                    return "× DISABLE THIS OPTION";
                case PerformanceTuningDirection.Narrow:
                    return "◁ NARROW THIS MASK";
                case PerformanceTuningDirection.UseMesh:
                    return "M USE THE MESH BACKEND";
                case PerformanceTuningDirection.Simplify:
                    return "S SIMPLIFY THE ASSET/SHAPE";
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(tuningDirection),
                        tuningDirection,
                        null);
            }
        }

        private static string GetShortLevelName(IndicatorPerformanceLevel level)
        {
            switch (level)
            {
                case IndicatorPerformanceLevel.Minimal:
                    return "MIN";
                case IndicatorPerformanceLevel.Low:
                    return "LOW";
                case IndicatorPerformanceLevel.Moderate:
                    return "MED";
                case IndicatorPerformanceLevel.High:
                    return "HIGH";
                case IndicatorPerformanceLevel.VeryHigh:
                    return "V.HIGH";
                default:
                    throw new ArgumentOutOfRangeException(nameof(level), level, null);
            }
        }

        private static string GetLevelName(IndicatorPerformanceLevel level)
        {
            return level == IndicatorPerformanceLevel.VeryHigh
                ? "Very High"
                : level.ToString();
        }

        private static Color GetLevelColor(IndicatorPerformanceLevel level)
        {
            switch (level)
            {
                case IndicatorPerformanceLevel.Minimal:
                    return new Color(0.34f, 0.38f, 0.43f, 0.95f);
                case IndicatorPerformanceLevel.Low:
                    return new Color(0.18f, 0.53f, 0.30f, 0.95f);
                case IndicatorPerformanceLevel.Moderate:
                    return new Color(0.68f, 0.48f, 0.07f, 0.95f);
                case IndicatorPerformanceLevel.High:
                    return new Color(0.78f, 0.29f, 0.06f, 0.95f);
                case IndicatorPerformanceLevel.VeryHigh:
                    return new Color(0.65f, 0.10f, 0.15f, 0.95f);
                default:
                    throw new ArgumentOutOfRangeException(nameof(level), level, null);
            }
        }
    }
}

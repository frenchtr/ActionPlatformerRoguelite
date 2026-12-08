using UnityEditor;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Editor
{
    public partial class IndicatorSettingsEditor
    {
        private void DrawConeSettings()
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
                    range,
                    0.1f,
                    100.0f,
                    "Range",
                    "How far the cone reaches.",
                    GetRangeHint());
                DrawSlider(
                    fov,
                    1.0f,
                    360.0f,
                    "FOV",
                    "Field of view of the cone. Runtime changes lerp the angle without rebuilding mesh topology.",
                    GetFootprintHint(
                        "A wider cone covers more screen or receiver area, but it does not increase the configured ray count."));
                DrawSlider(
                    fovLerpSpeed,
                    0.5f,
                    30.0f,
                    "FOV lerp speed",
                    "How fast the cone lerps toward a new runtime FOV.",
                    Minimal(
                        "Only affects how long a lightweight FOV coroutine runs after the value changes; it does not rebuild topology or add raycasts.",
                        PerformanceTuningDirection.Raise,
                        "Raise this if faster FOV settling is visually acceptable; the lightweight transition ends sooner. This is a tiny saving compared with Raycasts or solve frequency."));

                if (Application.isPlaying == false)
                {
                    DrawIntSlider(
                        raycasts,
                        3,
                        360,
                        "Raycasts",
                        "Number of angular interaction samples around the cone.",
                        GetRaycastCountHint(
                            "The cone issues one physics query per sample plus its final edge on every collision solve. It also smooths and uploads every sample each frame."));
                }

                DrawSlider(
                    timeBetweenRaycasts,
                    0.0f,
                    2.0f,
                    "Time between raycasts",
                    "Delay between collision solves.",
                    GetCollisionIntervalHint());
                DrawSlider(
                    hitLerpSpeed,
                    0.5f,
                    100.0f,
                    "Hit lerp speed",
                    "How fast the cone eases outward toward cleared hit points. Retraction remains immediate.",
                    Minimal(
                        "Changes interpolation response only. The cone still iterates over its samples each frame, so this value does not reduce query or update counts."));
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.Space(1);

            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawProperty(
                    obstacleMask,
                    "Obstacle mask",
                    "Physics layers that can block the indicator.",
                    GetPhysicsMaskHint(obstacleMask, useHitDetection.boolValue));
                DrawProperty(
                    useHitDetection,
                    "Use hit detection",
                    "Truncate each cone sample against obstacles.",
                    GetHitDetectionHint());

                DrawSurfaceFollowingSettings();

                DrawProperty(
                    drawDebug,
                    "Draw debug",
                    "Visualize collision and surface queries in the Scene view.",
                    GetDebugHint());
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.Space(1);

            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawSlider(
                    distortion,
                    0.0f,
                    0.2f,
                    "Distortion",
                    "Fine-tunes the cone artwork distortion.",
                    Minimal(
                        "The shader performs the same work regardless of the distortion amount; this value adds no physics or geometry work."));
                DrawSlider(
                    offset,
                    -1.0f,
                    1.0f,
                    "Offset",
                    "Moves the rendered edge relative to an obstacle hit.",
                    Minimal(
                        "Simple arithmetic applied to existing hit distances; it does not add casts, vertices, or draw calls."));
                EditorGUILayout.Space(2);
            }

            DrawColorSettings();
            DrawFillSettings();
        }

        private void DrawLineSettings(bool isBounce = false)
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
                    range,
                    0.1f,
                    80.0f,
                    "Range",
                    isBounce
                        ? "Total distance shared by every bounce segment."
                        : "How far the line reaches.",
                    GetRangeHint());
                DrawSlider(
                    meshWidth,
                    0.1f,
                    10.0f,
                    "Width",
                    "World-space width of the line.",
                    GetFootprintHint(
                        "Width does not change the configured ray count, but a larger transparent or decal footprint can increase pixel overdraw."));
                DrawSlider(
                    edgePadding,
                    0.0f,
                    2.0f,
                    "Edge padding",
                    "Moves the outer collision samples inward from the rendered edges.",
                    Minimal(
                        "Only changes ray origins. It does not change the number or frequency of physics queries."));
                if (isBounce)
                {
                    DrawIntSlider(
                        maxBounces,
                        0,
                        16,
                        "Max bounces",
                        "Maximum reflections. Zero behaves like a collision-truncated line.",
                        GetBounceHint());
                }
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.Space(1);

            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawIntSlider(
                    raycasts,
                    3,
                    300,
                    "Raycasts",
                    "Width samples used to find the nearest obstacle.",
                    GetRaycastCountHint(
                        isBounce
                            ? "Each trajectory segment casts this complete ray bundle. Max Bounces can therefore multiply this cost."
                            : "Every collision solve issues this many physics queries. Lower values can miss narrow edge collisions but cost less."));
                DrawSlider(
                    timeBetweenRaycasts,
                    0.0f,
                    2.0f,
                    "Time between raycasts",
                    "Delay between collision solves.",
                    GetCollisionIntervalHint());

                float maximumUpdateDistance = isBounce
                    ? Mathf.Max(1.0f, range.floatValue)
                    : 1.0f;
                DrawSlider(
                    minDistanceForUpdate,
                    0.0f,
                    maximumUpdateDistance,
                    "Min distance for update",
                    isBounce
                        ? "World-space dead zone for solved joints and endpoints. Changes at or below this distance are ignored."
                        : "World-space hit-point change required before the rendered shape is updated. Zero responds to every change.",
                    Low(
                        "A larger dead zone can avoid mesh/projector updates for tiny changes, but the physics solve still runs at the configured interval.",
                        PerformanceTuningDirection.Raise,
                        "Raise Min Distance until tiny hit jitter no longer redraws the shape. This saves render updates only; raise Time Between Raycasts to reduce physics work."));
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.Space(1);

            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawProperty(
                    obstacleMask,
                    "Obstacle mask",
                    "Physics layers that can block the indicator.",
                    GetPhysicsMaskHint(obstacleMask, useHitDetection.boolValue));
                DrawProperty(
                    useHitDetection,
                    "Use hit detection",
                    "Truncate or reflect the line against obstacles.",
                    GetHitDetectionHint());

                DrawSurfaceFollowingSettings();

                DrawProperty(
                    drawDebug,
                    "Draw debug",
                    "Visualize collision and surface queries in the Scene view.",
                    GetDebugHint());
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.Space(1);
            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                if (isBounce == false)
                {
                    DrawSlider(
                        offset,
                        0.0f,
                        1.0f,
                        "Offset",
                        "Stops the rendered line this far before a detected obstacle.",
                        Minimal(
                            "Simple arithmetic on an existing hit distance; it does not add casts, vertices, or draw calls."));
                }
                DrawSlider(
                    lerpTime,
                    0.01f,
                    1.0f,
                    "Lerp time",
                    isBounce
                        ? "Interpolation factor for automatic trajectory changes. 0.01 is slowest/smoothest; 1 updates immediately."
                        : "Interpolation factor while the line extends after an obstacle clears. 0.01 is slowest/smoothest; 1 updates immediately.",
                    Minimal(
                        "Changes interpolation math only. It does not change collision solve frequency; Min Distance controls whether small render updates are skipped."));
                if (isBounce)
                {
                    EditorGUILayout.HelpBox(
                        "Min Distance is measured in world units. Lerp Time is a per-update factor: lower values are smoother, while 1 is immediate.",
                        MessageType.Info);
                }
                EditorGUILayout.Space(2);
            }

            DrawColorSettings();
            DrawFillSettings();
        }

        private void DrawParabolicSettings()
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
                    endPointTarget,
                    "Target",
                    "Transform that defines the nominal landing point.",
                    Minimal(
                        "Reading one transform during a path refresh is negligible. Moving it more often causes more path refreshes only when your own code requests those updates."));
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
                    range,
                    0.1f,
                    100.0f,
                    "Range",
                    "How far the curve reaches at full aim.",
                    GetRangeHint());
                DrawSlider(
                    meshWidth,
                    0.1f,
                    10.0f,
                    "Width",
                    "World-space width of the parabolic ribbon.",
                    GetFootprintHint(
                        "Width does not add vertices, but a wider transparent mesh or projector can shade more pixels."));

                if (Application.isPlaying == false)
                {
                    DrawIntSlider(
                        parabolicPoints,
                        4,
                        400,
                        "Points",
                        "Vertex-pair samples along the mesh curve. The same topology stretches to any aim distance.",
                        GetVisualPointHint(
                            parabolicPoints,
                            "Each point creates two mesh vertices and is recalculated/uploaded whenever the trajectory refreshes.",
                            useDecal.boolValue));
                }

                DrawSlider(
                    textureTiling,
                    0.0f,
                    2.0f,
                    "Texture tiling",
                    "Texture repeats per world unit of curve length.",
                    Minimal(
                        "Changes one shader scale value. It does not change texture resolution, mesh detail, query count, or draw calls."));
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.Space(1);
            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawProperty(
                    adaptiveHeight,
                    "Adaptive height",
                    "Scale arc height with target distance instead of using one fixed height.",
                    Minimal(
                        "Adds only a few arithmetic operations during a path refresh and does not change point or physics-query counts."));

                if (adaptiveHeight.boolValue)
                {
                    DrawSlider(
                        heightPerDistance,
                        0.05f,
                        2.0f,
                        "Height per distance",
                        "Arc height as a fraction of aim distance.",
                        GetFootprintHint(
                            "Taller arcs can cover more transparent pixels in some camera views, but the sampled point count stays fixed."));
                    DrawSlider(
                        minHeight,
                        0.5f,
                        40.0f,
                        "Min height",
                        "Minimum adaptive arc height.",
                        GetFootprintHint(
                            "Height affects bounds and possible screen coverage, not geometry or query count."));
                    DrawSlider(
                        maxHeight,
                        1.0f,
                        80.0f,
                        "Max height",
                        "Maximum adaptive arc height.",
                        GetFootprintHint(
                            "Height affects bounds and possible screen coverage, not geometry or query count."));
                }
                else
                {
                    DrawSlider(
                        height,
                        5.0f,
                        80.0f,
                        "Height",
                        "Fixed maximum height of the parabolic curve.",
                        GetFootprintHint(
                            "Height affects bounds and possible screen coverage, not geometry or query count."));
                }
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.Space(1);
            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawProperty(
                    extendToGround,
                    "Extend to lower ground",
                    "Probe beneath the nominal landing point and, if needed, continue the descending path until it reaches Ground Mask or Max Total Range.",
                    GetGroundExtensionHint());
                if (extendToGround.boolValue)
                {
                    EditorGUI.indentLevel++;
                    DrawProperty(
                        groundMask,
                        "Ground mask",
                        "Walkable 3D layers that can receive the trajectory.",
                        GetPhysicsMaskHint(
                            groundMask,
                            IsGroundExtensionActive()));
                    DrawProperty(
                        groundProbeDistance,
                        "Downward probe",
                        "Maximum distance searched below the nominal landing point.",
                        Low(
                            "Longer physics rays may traverse more broadphase cells and candidate colliders, although this remains one direct probe per refresh.",
                            PerformanceTuningDirection.Lower,
                            "Lower Downward Probe to the greatest drop the trajectory must detect, leaving a small safety margin."));
                    DrawProperty(
                        maxTotalRange,
                        "Max total range",
                        "Indicator-local empty-air safety cap. The authored endpoint is never shortened.",
                        Low(
                            "A longer fallback makes each ground-check segment longer and can enlarge mesh/decal coverage, but Ground Checks controls the query count.",
                            PerformanceTuningDirection.Lower,
                            "Lower Max Total Range to the farthest valid empty-air trajectory. Reduce Ground Checks separately to lower query count."));
                    DrawIntSlider(
                        groundCheckResolution,
                        1,
                        512,
                        "Ground checks",
                        "Collision segments along the descending fallback, independent from visual Points.",
                        GetGroundCheckHint());
                    EditorGUI.indentLevel--;

                    if (groundMask.intValue == 0)
                    {
                        EditorGUILayout.HelpBox(
                            "Ground Mask is empty, so this trajectory will always use its Max Total Range fallback.",
                            MessageType.Warning);
                    }
                    if (maxTotalRange.floatValue < range.floatValue)
                    {
                        EditorGUILayout.HelpBox(
                            "Max Total Range is raised to at least Range when settings are applied.",
                            MessageType.Info);
                    }
                    if (indicator != null && indicator.Is2D)
                    {
                        EditorGUILayout.HelpBox(
                            "Ground extension uses 3D physics and is ignored in 2D mode.",
                            MessageType.Info);
                    }
                }
                EditorGUILayout.Space(2);
            }

            DrawColorSettings();
            DrawFillSettings();
        }

        private void DrawCurvedSettings()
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
                    range,
                    0.1f,
                    100.0f,
                    "Range",
                    "Lateral radius of the curved path.",
                    GetRangeHint());
                DrawSlider(
                    arcDegrees,
                    1.0f,
                    360.0f,
                    "Arc",
                    "Sweep angle; 360 degrees is a complete ring.",
                    GetFootprintHint(
                        "A longer arc can cover more pixels, while visual and collision sample counts remain independently fixed."));
                DrawProperty(
                    curveDirection,
                    "Direction",
                    "Whether the path sweeps left or right.",
                    Minimal(
                        "Only changes the sign used to evaluate the existing samples; it adds no geometry, queries, or draw calls."));
                DrawSlider(
                    ovalness,
                    0.05f,
                    4.0f,
                    "Ovalness",
                    "Forward radius relative to lateral radius; 1 is a circle.",
                    GetFootprintHint(
                        "Large values enlarge the path and decal projection footprint, which can increase transparent/decal pixel coverage."));
                DrawSlider(
                    thickness,
                    0.1f,
                    20.0f,
                    "Thickness",
                    "Width of the curved indicator strip.",
                    GetFootprintHint(
                        "Thickness does not add vertices or casts, but wider transparent/decal coverage can increase overdraw."));

                if (Application.isPlaying == false)
                {
                    DrawIntSlider(
                        curvedPoints,
                        4,
                        400,
                        "Points",
                        "Visual center samples along the curved path.",
                        GetVisualPointHint(
                            curvedPoints,
                            "Each point creates two mesh vertices and is recalculated when the rendered collision path changes."));
                }

                DrawSlider(
                    textureTiling,
                    0.0f,
                    2.0f,
                    "Texture tiling",
                    "Texture repeats per world unit of path length.",
                    Minimal(
                        "Changes one shader scale value and does not alter texture resolution, visual points, physics queries, or draw calls."));
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.Space(1);
            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.Space(2);
                DrawProperty(
                    useHitDetection,
                    "Use hit detection",
                    "Stop the curve at its first collision.",
                    GetHitDetectionHint());
                if (useHitDetection.boolValue)
                {
                    DrawIntSlider(
                        curvedHitResolution,
                        1,
                        512,
                        "Hit resolution",
                        "Exact number of curve-segment physics queries per collision solve.",
                        GetCollisionResolutionHint(
                            curvedHitResolution,
                            "Higher values catch smaller obstacles and follow tight bends more accurately, with directly proportional physics and path-sampling cost."));
                    DrawSlider(
                        timeBetweenRaycasts,
                        0.0f,
                        2.0f,
                        "Time between raycasts",
                        "Delay between collision solves.",
                        GetCollisionIntervalHint());
                    DrawSlider(
                        minDistanceForUpdate,
                        0.0f,
                        Mathf.Max(1.0f, range.floatValue),
                        "Min distance for update",
                        "World-space dead zone for automatic rendered-curve changes.",
                        Low(
                            "A larger dead zone can skip path uploads for tiny changes, but collision sampling and comparison still run at the configured interval.",
                            PerformanceTuningDirection.Raise,
                            "Raise Min Distance until small collision jitter can be ignored. To reduce physics rather than only redraws, raise Time Between Raycasts."));
                    DrawSlider(
                        lerpTime,
                        0.01f,
                        1.0f,
                        "Lerp time",
                        "Interpolation factor for automatic collision changes; 0.01 is slowest and 1 is immediate.",
                        Minimal(
                            "Changes interpolation math only. It does not reduce collision solves or sample counts."));
                    DrawProperty(
                        obstacleMask,
                        "Obstacle mask",
                        "Physics layers that can block the curve.",
                        GetPhysicsMaskHint(obstacleMask, true));
                    DrawSurfaceFollowingSettings();
                    DrawSlider(
                        offset,
                        0.0f,
                        2.0f,
                        "Surface offset",
                        "Path-space setback from the exact hit.",
                        Minimal(
                            "Uses existing sampled distances and does not add physics queries, vertices, or draw calls."));
                    DrawProperty(
                        drawDebug,
                        "Draw debug",
                        "Visualize each sampled curve segment in the Scene view.",
                        GetDebugHint());
                }
                EditorGUILayout.Space(2);
            }

            DrawColorSettings();
            DrawFillSettings();
        }

        private void DrawSurfaceFollowingSettings()
        {
            if (useHitDetection.boolValue == false) return;

            DrawProperty(
                followSurface,
                "Follow surface",
                "Sample walkable terrain and bend 3D obstacle rays over hills instead of casting in a flat plane.",
                GetSurfaceFollowingHint());
            if (followSurface.boolValue == false) return;

            EditorGUI.indentLevel++;
            DrawProperty(
                surfaceMask,
                "Surface mask",
                "Walkable terrain layers used to shape the ray path. Keep them separate from the obstacle mask.",
                GetPhysicsMaskHint(
                    surfaceMask,
                    IsSurfaceFollowingActive()));
            DrawSlider(
                surfaceProbeDistance,
                0.1f,
                50.0f,
                "Probe distance",
                "Vertical search distance above and below every terrain sample.",
                GetSurfaceProbeHint());
            DrawSlider(
                surfaceSampleDistance,
                0.05f,
                10.0f,
                "Sample spacing",
                "Maximum horizontal distance between terrain samples; smaller values follow sharper terrain.",
                GetSurfaceSpacingHint());
            DrawSlider(
                surfaceRayOffset,
                0.0f,
                2.0f,
                "Ray height",
                "Height above sampled terrain used for obstacle rays.",
                Minimal(
                    "Only offsets already-created ray origins and does not change sample, query, vertex, or draw-call counts."));
            EditorGUI.indentLevel--;

            if ((surfaceMask.intValue & obstacleMask.intValue) != 0)
            {
                EditorGUILayout.HelpBox(
                    "Surface and obstacle masks overlap. Put walkable terrain on separate layers so it shapes the path without blocking it.",
                    MessageType.Warning);
            }

            if (indicator != null && indicator.Is2D)
            {
                EditorGUILayout.HelpBox(
                    "Surface following applies only to 3D physics; 2D indicators keep their XY collision path.",
                    MessageType.Info);
            }
        }

    }
}

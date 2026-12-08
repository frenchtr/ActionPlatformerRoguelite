using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Editor
{
    internal static partial class IndicatorPerformanceEstimator
    {
        private static void AddDrivers(
            IndicatorPerformanceProfile profile,
            IndicatorPerformanceEstimate estimate)
        {
            if (estimate.PhysicsQueriesPerSolve > 0)
            {
                string qualifier = estimate.QueryCountIsWorstCase
                    ? "Up to "
                    : string.Empty;
                string frequency = estimate.UsesContinuousCollisionSolves
                    ? estimate.SolvesPerSecondAt60Fps >= ReferenceFrameRate - 0.01f
                        ? " every frame"
                        : $" at up to {estimate.SolvesPerSecondAt60Fps:0.#} solves/second"
                    : " per path refresh";
                estimate.Drivers.Add(
                    $"{qualifier}{estimate.PhysicsQueriesPerSolve:N0} physics queries" +
                    frequency + ".");
            }

            if (profile.FollowSurface && profile.UseHitDetection)
            {
                estimate.Drivers.Add(
                    profile.IndicatorType == IndicatorType.CONE ||
                    profile.IndicatorType == IndicatorType.LINE ||
                    profile.IndicatorType == IndicatorType.LINE_BOUNCE
                        ? "Surface following subdivides each width/angle ray into terrain probes and obstacle casts; these paths are not job-batched."
                        : "Surface following adds one terrain projection query per collision sample before obstacle casts.");
            }

            if (profile.UseDecal && estimate.RenderObjectCount > 1)
            {
                string qualifier = profile.IndicatorType == IndicatorType.LINE_BOUNCE
                    ? "Up to "
                    : string.Empty;
                estimate.Drivers.Add(
                    $"{qualifier}{estimate.RenderObjectCount:N0} decal projectors add culling, update, draw, and overdraw work.");
            }
            else if (profile.UseDecal)
            {
                estimate.Drivers.Add(
                    "The decal backend projects a volume onto receiving geometry and is usually heavier than the single mesh backend.");
            }

            if (estimate.MeshVertexCount >= 200)
            {
                estimate.Drivers.Add(
                    $"The mesh uses {estimate.MeshVertexCount:N0} vertices and its sampled path data is rebuilt when the shape changes.");
            }

            if (profile.DrawDebug && estimate.PhysicsQueriesPerSolve > 0)
            {
                estimate.Drivers.Add(
                    "Debug visualization submits a line for many physics queries and can make the Editor or development builds slower.");
            }

            if (profile.AlwaysDisplay)
            {
                estimate.Drivers.Add(
                    "Always Display keeps rendering and collision updates active even while the player is not aiming.");
            }

            if (estimate.Drivers.Count == 0)
            {
                estimate.Drivers.Add(
                    "This setup has no recurring collision queries and uses a small render shape.");
            }
        }

        private static void AddRecommendations(
            IndicatorPerformanceProfile profile,
            IndicatorPerformanceEstimate estimate)
        {
            if (profile.FollowSurface && profile.UseHitDetection)
            {
                estimate.Recommendations.Add(
                    "× Disable Follow Surface when a flat collision plane is acceptable; this removes the extra terrain projection queries.");
                if (profile.IndicatorType == IndicatorType.CONE ||
                    profile.IndicatorType == IndicatorType.LINE ||
                    profile.IndicatorType == IndicatorType.LINE_BOUNCE)
                {
                    int segments = Mathf.Max(
                        1,
                        Mathf.CeilToInt(
                            profile.Range / profile.SurfaceSampleDistance));
                    if (segments > 12)
                    {
                        float suggestedSpacing = Mathf.Min(
                            10.0f,
                            Mathf.Max(
                                profile.SurfaceSampleDistance * 2.0f,
                                profile.Range / 12.0f));
                        estimate.Recommendations.Add(
                            $"↑ Increase Surface Sample Spacing from {profile.SurfaceSampleDistance:0.##} toward {suggestedSpacing:0.##}; halving sample density roughly halves surface-profile queries.");
                    }
                }
            }

            if (estimate.UsesContinuousCollisionSolves)
            {
                if (profile.TimeBetweenRaycasts <= 0.0001f)
                {
                    estimate.Recommendations.Add(
                        "↑ Increase Time Between Raycasts from 0 to roughly 0.05–0.15 seconds so collision does not solve every frame.");
                }
                else if (profile.TimeBetweenRaycasts < 0.05f)
                {
                    estimate.Recommendations.Add(
                        $"↑ Increase Time Between Raycasts above {profile.TimeBetweenRaycasts:0.###} seconds to reduce solve frequency nearly proportionally.");
                }
            }

            switch (profile.IndicatorType)
            {
                case IndicatorType.CONE:
                    if (profile.UseHitDetection && profile.Raycasts > 32)
                    {
                        estimate.Recommendations.Add(
                            $"↓ Reduce Raycasts from {profile.Raycasts:N0} toward 16–32, then verify cone-edge smoothness and narrow obstacles.");
                    }
                    break;

                case IndicatorType.LINE:
                    if (profile.UseHitDetection && profile.Raycasts > 7)
                    {
                        estimate.Recommendations.Add(
                            $"↓ Reduce Raycasts from {profile.Raycasts:N0} toward 3–7, then verify collisions across the line width.");
                    }
                    break;

                case IndicatorType.LINE_BOUNCE:
                    if (profile.UseHitDetection && profile.MaxBounces > 1)
                    {
                        estimate.Recommendations.Add(
                            $"↓ Reduce Max Bounces from {profile.MaxBounces:N0}; every allowed reflection can add another complete ray bundle" +
                            (profile.UseDecal ? " and another projector." : "."));
                    }
                    if (profile.UseHitDetection && profile.Raycasts > 7)
                    {
                        estimate.Recommendations.Add(
                            $"↓ Reduce Raycasts from {profile.Raycasts:N0} toward 3–7 per bounce segment.");
                    }
                    break;

                case IndicatorType.PARABOLIC:
                    if (profile.UseDecal == false && profile.ParabolicPoints > 96)
                    {
                        estimate.Recommendations.Add(
                            $"↓ Reduce Points from {profile.ParabolicPoints:N0} toward 48–96 while checking the arc silhouette.");
                    }
                    if (profile.ExtendToGround && profile.GroundCheckResolution > 32)
                    {
                        estimate.Recommendations.Add(
                            $"↓ Reduce Ground Checks from {profile.GroundCheckResolution:N0} toward 16–32 unless landing surfaces are very small.");
                    }
                    break;

                case IndicatorType.CURVED:
                    if (profile.UseHitDetection && profile.CurvedHitResolution > 24)
                    {
                        estimate.Recommendations.Add(
                            $"↓ Reduce Hit Resolution from {profile.CurvedHitResolution:N0} toward 16–24, then test the smallest obstacle and sharpest bend.");
                    }
                    if (profile.CurvedPoints > 96)
                    {
                        estimate.Recommendations.Add(
                            $"↓ Reduce Points from {profile.CurvedPoints:N0} toward 48–96 after collision resolution is tuned.");
                    }
                    break;

                case IndicatorType.CUSTOM:
                    if (profile.UseHitDetection && profile.SplineHitResolution > 24)
                    {
                        estimate.Recommendations.Add(
                            $"↓ Reduce Raycast Detail from {profile.SplineHitResolution:N0} toward 12–24, then test small colliders and sharp spline bends.");
                    }
                    if (profile.UseDecal && profile.SplineDecalResolution > 16)
                    {
                        estimate.Recommendations.Add(
                            $"↓ Reduce Decal Detail from {profile.SplineDecalResolution:N0} toward 8–16; every segment is a separate projector.");
                    }
                    if (profile.SplinePoints > 64)
                    {
                        estimate.Recommendations.Add(
                            $"↓ Reduce Visual Detail from {profile.SplinePoints:N0} toward 32–64 after collision and decal detail are tuned.");
                    }
                    break;
            }

            if (profile.UseDecal &&
                (estimate.RenderObjectCount > 1 ||
                 estimate.RenderingLevel >= IndicatorPerformanceLevel.High))
            {
                estimate.Recommendations.Add(
                    "M Switch Use Terrain Decal off when terrain conformity is unnecessary; the mesh backend uses one render object and avoids projected overdraw.");
            }
            if (profile.UseDecal && profile.DecalProjectionDepth > 10.0f)
            {
                estimate.Recommendations.Add(
                    $"↓ Reduce Projection Depth from {profile.DecalProjectionDepth:0.##} to the smallest volume that still covers terrain height changes.");
            }
            if (profile.UseDecal && profile.DecalDrawDistance > 100.0f)
            {
                estimate.Recommendations.Add(
                    $"↓ Reduce Draw Distance from {profile.DecalDrawDistance:0.##} so cameras cull the projector sooner.");
            }
            if (profile.DrawDebug && estimate.PhysicsQueriesPerSolve > 0)
            {
                estimate.Recommendations.Add(
                    "× Disable Draw Debug while profiling or shipping to remove per-query Scene-view line submission.");
            }
            if (profile.AlwaysDisplay)
            {
                estimate.Recommendations.Add(
                    "× Disable Always Display so rendering and recurring collision solves stop when the player is not aiming.");
            }

            if (estimate.Recommendations.Count == 0)
            {
                estimate.Recommendations.Add(
                    "No urgent per-setting reduction is indicated. Next optimize the number of simultaneously visible indicators and verify on target hardware.");
            }
        }

    }
}

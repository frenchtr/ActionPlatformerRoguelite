using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Editor
{
    /// <summary>
    /// Produces a deliberately relative editor estimate. It models work created by
    /// the package itself; cameras, receiver coverage, collider complexity, hardware,
    /// and the number of simultaneously visible indicators still need profiling.
    /// </summary>
    internal static partial class IndicatorPerformanceEstimator
    {
        internal const float ReferenceFrameRate = 60.0f;

        public static IndicatorPerformanceEstimate Estimate(
            IndicatorPerformanceProfile profile)
        {
            Sanitize(ref profile);

            var estimate = new IndicatorPerformanceEstimate();
            EstimatePhysics(profile, estimate);
            EstimateCpu(profile, estimate);
            EstimateRendering(profile, estimate);

            float maximumCategory = Mathf.Max(
                estimate.CpuScore,
                estimate.PhysicsScore,
                estimate.RenderingScore);
            float averageCategory =
                (estimate.CpuScore + estimate.PhysicsScore +
                 estimate.RenderingScore) / 3.0f;
            estimate.OverallScore = Mathf.Clamp(
                maximumCategory * 0.55f + averageCategory * 0.45f,
                0.0f,
                100.0f);

            estimate.CpuLevel = GetLevel(estimate.CpuScore);
            estimate.PhysicsLevel = GetLevel(estimate.PhysicsScore);
            estimate.RenderingLevel = GetLevel(estimate.RenderingScore);
            estimate.OverallLevel = GetLevel(estimate.OverallScore);

            AddDrivers(profile, estimate);
            AddRecommendations(profile, estimate);
            return estimate;
        }

        public static IndicatorPerformanceLevel GetLevel(float score)
        {
            if (score < 10.0f) return IndicatorPerformanceLevel.Minimal;
            if (score < 30.0f) return IndicatorPerformanceLevel.Low;
            if (score < 50.0f) return IndicatorPerformanceLevel.Moderate;
            if (score < 70.0f) return IndicatorPerformanceLevel.High;
            return IndicatorPerformanceLevel.VeryHigh;
        }

        private static void EstimatePhysics(
            IndicatorPerformanceProfile profile,
            IndicatorPerformanceEstimate estimate)
        {
            int queryCount = 0;
            bool continuous = false;
            bool worstCase = false;

            switch (profile.IndicatorType)
            {
                case IndicatorType.CONE:
                    if (profile.UseHitDetection)
                    {
                        queryCount = profile.Raycasts + 1;
                        continuous = true;
                        if (profile.FollowSurface)
                        {
                            queryCount = SaturatingMultiply(
                                queryCount,
                                GetSurfaceQueriesPerPath(profile));
                            worstCase = true;
                        }
                    }
                    break;

                case IndicatorType.LINE:
                    if (profile.UseHitDetection)
                    {
                        queryCount = profile.Raycasts;
                        continuous = true;
                        if (profile.FollowSurface)
                        {
                            queryCount = SaturatingMultiply(
                                queryCount,
                                GetSurfaceQueriesPerPath(profile));
                            worstCase = true;
                        }
                    }
                    break;

                case IndicatorType.LINE_BOUNCE:
                    if (profile.UseHitDetection)
                    {
                        int bundleCount = profile.MaxBounces + 1;
                        queryCount = SaturatingMultiply(
                            profile.Raycasts,
                            bundleCount);
                        continuous = true;
                        worstCase = profile.MaxBounces > 0;
                        if (profile.FollowSurface)
                        {
                            queryCount = SaturatingMultiply(
                                queryCount,
                                GetSurfaceQueriesPerPath(profile));
                            worstCase = true;
                        }
                    }
                    break;

                case IndicatorType.CURVED:
                    if (profile.UseHitDetection)
                    {
                        queryCount = profile.CurvedHitResolution;
                        continuous = true;
                        if (profile.FollowSurface)
                        {
                            queryCount = SaturatingAdd(
                                queryCount,
                                profile.CurvedHitResolution + 1);
                        }
                    }
                    break;

                case IndicatorType.CUSTOM:
                    if (profile.UseHitDetection)
                    {
                        queryCount = profile.SplineHitResolution;
                        continuous = true;
                        if (profile.FollowSurface)
                        {
                            queryCount = SaturatingAdd(
                                queryCount,
                                profile.SplineHitResolution + 1);
                        }
                    }
                    break;

                case IndicatorType.PARABOLIC:
                    if (profile.ExtendToGround && profile.Is2D == false &&
                        profile.HasGroundMask)
                    {
                        // One direct downward probe, followed by at most this many
                        // descending trajectory segment checks when the probe misses.
                        queryCount = SaturatingAdd(
                            1,
                            profile.GroundCheckResolution);
                        worstCase = true;
                    }
                    break;
            }

            estimate.PhysicsQueriesPerSolve = queryCount;
            estimate.UsesContinuousCollisionSolves = continuous;
            estimate.QueryCountIsWorstCase = worstCase;
            estimate.SolvesPerSecondAt60Fps = continuous
                ? GetSolveRate(profile.TimeBetweenRaycasts)
                : 0.0f;

            if (queryCount <= 0)
            {
                estimate.PhysicsScore = 0.0f;
                return;
            }

            if (continuous)
            {
                float queriesPerSecond =
                    queryCount * estimate.SolvesPerSecondAt60Fps;

                // Flat 3D paths submit RaycastCommand batches. Curved/custom
                // surface paths retain a batched obstacle half but add synchronous
                // projection probes. 2D and subdivided line/cone/bounce paths run
                // their casts synchronously.
                if (profile.Is2D == false)
                {
                    if (profile.FollowSurface == false)
                    {
                        queriesPerSecond *= 0.65f;
                    }
                    else if (profile.IndicatorType == IndicatorType.CURVED ||
                             profile.IndicatorType == IndicatorType.CUSTOM)
                    {
                        queriesPerSecond *= 0.82f;
                    }
                }
                estimate.PhysicsScore = ScoreContinuousQueries(queriesPerSecond);
            }
            else
            {
                estimate.PhysicsScore = ScoreQueriesPerRefresh(queryCount);
            }
        }

        private static void EstimateCpu(
            IndicatorPerformanceProfile profile,
            IndicatorPerformanceEstimate estimate)
        {
            float score;
            switch (profile.IndicatorType)
            {
                case IndicatorType.CONE:
                    score = 7.0f + profile.Raycasts / 360.0f * 16.0f;
                    if (profile.UseHitDetection)
                        score += estimate.PhysicsScore * 0.20f;
                    break;

                case IndicatorType.LINE:
                    score = 5.0f;
                    if (profile.UseHitDetection)
                        score += estimate.PhysicsScore * 0.14f;
                    break;

                case IndicatorType.LINE_BOUNCE:
                    score = 8.0f;
                    if (profile.UseHitDetection)
                    {
                        score += profile.MaxBounces * 1.75f;
                        score += estimate.PhysicsScore * 0.20f;
                    }
                    break;

                case IndicatorType.PARABOLIC:
                    score = 6.0f + (profile.UseDecal
                        ? 0.0f
                        : profile.ParabolicPoints / 400.0f * 24.0f);
                    if (profile.ExtendToGround && profile.Is2D == false)
                    {
                        score += profile.GroundCheckResolution / 512.0f * 22.0f;
                        score += estimate.PhysicsScore * 0.12f;
                    }
                    break;

                case IndicatorType.TARGET:
                    score = 3.0f;
                    break;

                case IndicatorType.CURVED:
                    score = 8.0f + profile.CurvedPoints / 400.0f * 23.0f;
                    if (profile.UseHitDetection)
                    {
                        score += profile.CurvedHitResolution / 512.0f * 14.0f;
                        score += estimate.PhysicsScore * 0.16f;
                    }
                    break;

                case IndicatorType.CUSTOM:
                    score = 10.0f + profile.SplinePoints / 400.0f * 24.0f;
                    if (profile.UseHitDetection)
                    {
                        score += profile.SplineHitResolution / 512.0f * 16.0f;
                        score += estimate.PhysicsScore * 0.18f;
                    }
                    break;

                default:
                    score = 5.0f;
                    break;
            }

            if (profile.FollowSurface && profile.UseHitDetection)
                score += 15.0f * estimate.SolvesPerSecondAt60Fps / ReferenceFrameRate;

            int projectorCount = GetProjectorCount(profile);
            if (profile.UseDecal && projectorCount > 1)
            {
                float projectorUpdateCost = projectorCount *
                                            (estimate.UsesContinuousCollisionSolves
                                                ? estimate.SolvesPerSecondAt60Fps /
                                                  ReferenceFrameRate
                                                : 0.25f);
                score += Mathf.Min(35.0f, projectorUpdateCost * 0.5f);
            }

            if (profile.DrawDebug && estimate.PhysicsQueriesPerSolve > 0)
            {
                float debugLines = estimate.PhysicsQueriesPerSolve *
                                   (estimate.UsesContinuousCollisionSolves
                                       ? estimate.SolvesPerSecondAt60Fps /
                                         ReferenceFrameRate
                                       : 0.25f);
                score += Mathf.Min(15.0f, 2.0f + debugLines / 40.0f);
            }

            estimate.CpuScore = Mathf.Clamp(score, 0.0f, 100.0f);
        }

        private static void EstimateRendering(
            IndicatorPerformanceProfile profile,
            IndicatorPerformanceEstimate estimate)
        {
            estimate.RenderObjectCount = profile.UseDecal
                ? GetProjectorCount(profile)
                : 1;
            estimate.MeshVertexCount = profile.UseDecal
                ? 0
                : GetMeshVertexCount(profile);

            float score;
            if (profile.UseDecal)
            {
                score = 20.0f;
                score += Mathf.Min(
                    62.0f,
                    Mathf.Max(0, estimate.RenderObjectCount - 1) * 1.35f);
                if (profile.DecalDrawDistance > 250.0f) score += 10.0f;
                else if (profile.DecalDrawDistance > 100.0f) score += 5.0f;
                if (profile.DecalProjectionDepth > 30.0f) score += 8.0f;
                else if (profile.DecalProjectionDepth > 10.0f) score += 4.0f;
            }
            else
            {
                score = 6.0f + Mathf.Min(
                    25.0f,
                    estimate.MeshVertexCount / 800.0f * 25.0f);
            }

            float footprint = EstimateFootprint(profile);
            if (footprint > 10000.0f) score += 16.0f;
            else if (footprint > 2500.0f) score += 11.0f;
            else if (footprint > 500.0f) score += 6.0f;
            else if (footprint > 100.0f) score += 3.0f;

            estimate.RenderingScore = Mathf.Clamp(score, 0.0f, 100.0f);
        }

        private static int GetSurfaceQueriesPerPath(
            IndicatorPerformanceProfile profile)
        {
            int segmentCount = Mathf.Max(
                1,
                Mathf.CeilToInt(
                    profile.Range / profile.SurfaceSampleDistance));
            return SaturatingAdd(1, SaturatingMultiply(segmentCount, 2));
        }

        private static float GetSolveRate(float interval)
        {
            return interval <= 0.0001f
                ? ReferenceFrameRate
                : Mathf.Min(ReferenceFrameRate, 1.0f / interval);
        }

        private static float ScoreContinuousQueries(float queriesPerSecond)
        {
            if (queriesPerSecond <= 0.0f) return 0.0f;
            if (queriesPerSecond <= 60.0f)
                return Mathf.Lerp(5.0f, 20.0f, queriesPerSecond / 60.0f);
            if (queriesPerSecond <= 600.0f)
                return Mathf.Lerp(20.0f, 45.0f,
                    (queriesPerSecond - 60.0f) / 540.0f);
            if (queriesPerSecond <= 3000.0f)
                return Mathf.Lerp(45.0f, 75.0f,
                    (queriesPerSecond - 600.0f) / 2400.0f);
            if (queriesPerSecond <= 10000.0f)
                return Mathf.Lerp(75.0f, 95.0f,
                    (queriesPerSecond - 3000.0f) / 7000.0f);
            return 100.0f;
        }

        private static float ScoreQueriesPerRefresh(int queryCount)
        {
            if (queryCount <= 0) return 0.0f;
            if (queryCount <= 16)
                return Mathf.Lerp(5.0f, 20.0f, queryCount / 16.0f);
            if (queryCount <= 64)
                return Mathf.Lerp(20.0f, 40.0f,
                    (queryCount - 16.0f) / 48.0f);
            if (queryCount <= 256)
                return Mathf.Lerp(40.0f, 70.0f,
                    (queryCount - 64.0f) / 192.0f);
            return Mathf.Lerp(70.0f, 100.0f,
                Mathf.Clamp01((queryCount - 256.0f) / 1024.0f));
        }

        private static int GetProjectorCount(IndicatorPerformanceProfile profile)
        {
            if (profile.UseDecal == false) return 0;
            switch (profile.IndicatorType)
            {
                case IndicatorType.LINE_BOUNCE:
                    return profile.UseHitDetection
                        ? Mathf.Max(1, profile.MaxBounces + 1)
                        : 1;
                case IndicatorType.CUSTOM:
                    return Mathf.Max(1, profile.SplineDecalResolution);
                default:
                    return 1;
            }
        }

        private static int GetMeshVertexCount(IndicatorPerformanceProfile profile)
        {
            switch (profile.IndicatorType)
            {
                case IndicatorType.CONE:
                    return profile.Raycasts + 2;
                case IndicatorType.LINE:
                    return 6;
                case IndicatorType.LINE_BOUNCE:
                    return profile.UseHitDetection ? (profile.MaxBounces + 2) * 2 : 4;
                case IndicatorType.PARABOLIC:
                    return profile.ParabolicPoints * 2;
                case IndicatorType.TARGET:
                    return 4;
                case IndicatorType.CURVED:
                    return profile.CurvedPoints * 2;
                case IndicatorType.CUSTOM:
                    return profile.SplinePoints * 2;
                default:
                    return 0;
            }
        }

        private static float EstimateFootprint(IndicatorPerformanceProfile profile)
        {
            switch (profile.IndicatorType)
            {
                case IndicatorType.CONE:
                    return profile.Range * profile.Range *
                           Mathf.Clamp(profile.FieldOfView / 360.0f, 0.01f, 1.0f);
                case IndicatorType.LINE:
                case IndicatorType.LINE_BOUNCE:
                case IndicatorType.PARABOLIC:
                case IndicatorType.CUSTOM:
                    return profile.Range * profile.Width;
                case IndicatorType.TARGET:
                    return profile.RadialSize * profile.RadialSize;
                case IndicatorType.CURVED:
                    return profile.UseDecal
                        ? profile.Range * profile.Range * profile.Ovalness * 4.0f
                        : profile.Range * profile.Width *
                          Mathf.Clamp(profile.ArcDegrees / 90.0f, 0.1f, 4.0f);
                default:
                    return 0.0f;
            }
        }

        private static void Sanitize(ref IndicatorPerformanceProfile profile)
        {
            profile.Range = Mathf.Max(0.01f, profile.Range);
            profile.Width = Mathf.Max(0.01f, profile.Width);
            profile.RadialSize = Mathf.Max(0.01f, profile.RadialSize);
            profile.FieldOfView = Mathf.Clamp(profile.FieldOfView, 1.0f, 360.0f);
            profile.ArcDegrees = Mathf.Clamp(profile.ArcDegrees, 1.0f, 360.0f);
            profile.Ovalness = Mathf.Clamp(profile.Ovalness, 0.05f, 4.0f);
            profile.TimeBetweenRaycasts = Mathf.Max(0.0f, profile.TimeBetweenRaycasts);
            profile.SurfaceSampleDistance = Mathf.Max(
                0.05f,
                profile.SurfaceSampleDistance);
            profile.DecalProjectionDepth = Mathf.Max(
                0.01f,
                profile.DecalProjectionDepth);
            profile.DecalDrawDistance = Mathf.Max(0.0f, profile.DecalDrawDistance);
            profile.Raycasts = Mathf.Clamp(profile.Raycasts, 3, 360);
            profile.MaxBounces = Mathf.Clamp(profile.MaxBounces, 0, 16);
            profile.ParabolicPoints = Mathf.Clamp(profile.ParabolicPoints, 4, 400);
            profile.GroundCheckResolution = Mathf.Clamp(
                profile.GroundCheckResolution,
                1,
                512);
            profile.CurvedPoints = Mathf.Clamp(profile.CurvedPoints, 4, 400);
            profile.CurvedHitResolution = Mathf.Clamp(
                profile.CurvedHitResolution,
                1,
                512);
            profile.SplinePoints = Mathf.Clamp(profile.SplinePoints, 4, 400);
            profile.SplineHitResolution = Mathf.Clamp(
                profile.SplineHitResolution,
                1,
                512);
            profile.SplineDecalResolution = Mathf.Clamp(
                profile.SplineDecalResolution,
                1,
                128);
            bool supportsCollision = profile.IndicatorType == IndicatorType.CONE ||
                profile.IndicatorType == IndicatorType.LINE ||
                profile.IndicatorType == IndicatorType.LINE_BOUNCE ||
                profile.IndicatorType == IndicatorType.CURVED ||
                profile.IndicatorType == IndicatorType.CUSTOM;
            profile.UseHitDetection &= supportsCollision;
            profile.FollowSurface &= profile.UseHitDetection && profile.Is2D == false;
            profile.ExtendToGround &= profile.IndicatorType == IndicatorType.PARABOLIC &&
                profile.Is2D == false;
        }

        private static int SaturatingMultiply(int left, int right)
        {
            long value = (long)left * right;
            return value >= int.MaxValue ? int.MaxValue : (int)value;
        }

        private static int SaturatingAdd(int left, int right)
        {
            long value = (long)left + right;
            return value >= int.MaxValue ? int.MaxValue : (int)value;
        }
    }
}

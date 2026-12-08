using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Shared collision operations for paths represented by ordered world-space
    /// samples. Curved and custom indicators keep shape evaluation separate while
    /// reusing the same exact-N 2D/3D casts and path-distance setback calculation.
    /// </summary>
    internal static class SampledPathCollisionUtility
    {
        internal const float MinimumSegmentLength = 0.00001f;

        public static void EnsureNativeBuffers(
            ref NativeArray<RaycastCommand> commands,
            ref NativeArray<RaycastHit> results,
            int resolution,
            bool required,
            Allocator allocator)
        {
            bool buffersMatch = required
                ? commands.IsCreated && results.IsCreated &&
                  commands.Length == resolution && results.Length == resolution
                : commands.IsCreated == false && results.IsCreated == false;
            if (buffersMatch) return;

            DisposeNativeBuffers(ref commands, ref results);
            if (required == false) return;

            commands = new NativeArray<RaycastCommand>(
                resolution,
                allocator,
                NativeArrayOptions.UninitializedMemory);
            results = new NativeArray<RaycastHit>(
                resolution,
                allocator,
                NativeArrayOptions.UninitializedMemory);
        }

        public static void DisposeNativeBuffers(
            ref NativeArray<RaycastCommand> commands,
            ref NativeArray<RaycastHit> results)
        {
            if (commands.IsCreated) commands.Dispose();
            if (results.IsCreated) results.Dispose();
        }

        public static bool TryFindFirstHit3D(
            Vector3[] pathPoints,
            int resolution,
            NativeArray<RaycastCommand> commands,
            NativeArray<RaycastHit> results,
            LayerMask obstacleMask,
            Vector3 fallbackDirection,
            bool drawDebug,
            float debugDuration,
            out int hitSegment,
            out float distanceIntoHitSegment)
        {
            QueryParameters query = new QueryParameters(obstacleMask);
            for (int segmentIndex = 0; segmentIndex < resolution; segmentIndex++)
            {
                Vector3 start = pathPoints[segmentIndex];
                Vector3 segment = pathPoints[segmentIndex + 1] - start;
                float distance = segment.magnitude;
                Vector3 direction = distance > MinimumSegmentLength
                    ? segment / distance
                    : fallbackDirection;

                commands[segmentIndex] = new RaycastCommand(
                    start,
                    direction,
                    query,
                    Mathf.Max(distance, MinimumSegmentLength));

                if (drawDebug)
                    Debug.DrawRay(start, direction * distance, Color.red, debugDuration);
            }

            JobHandle handle = RaycastCommand.ScheduleBatch(commands, results, 8);
            handle.Complete();

            // Traversal order is authoritative even when a later path sample is
            // physically closer to the origin in world space.
            for (int segmentIndex = 0; segmentIndex < resolution; segmentIndex++)
            {
                RaycastHit hit = results[segmentIndex];
                if (hit.collider == null) continue;

                hitSegment = segmentIndex;
                distanceIntoHitSegment = hit.distance;
                return true;
            }

            hitSegment = -1;
            distanceIntoHitSegment = 0.0f;
            return false;
        }

        public static bool TryFindFirstHit2D(
            Vector3[] pathPoints,
            int resolution,
            RaycastHit2D[] hitBuffer,
            LayerMask obstacleMask,
            Vector3 fallbackDirection,
            bool drawDebug,
            float debugDuration,
            out int hitSegment,
            out float distanceIntoHitSegment)
        {
            hitSegment = -1;
            distanceIntoHitSegment = 0.0f;
            for (int segmentIndex = 0; segmentIndex < resolution; segmentIndex++)
            {
                Vector3 start = pathPoints[segmentIndex];
                Vector3 segment = pathPoints[segmentIndex + 1] - start;
                float distance = segment.magnitude;
                Vector3 direction = distance > MinimumSegmentLength
                    ? segment / distance
                    : fallbackDirection;

                int hitCount = Physics2D.RaycastNonAlloc(
                    start,
                    direction,
                    hitBuffer,
                    Mathf.Max(distance, MinimumSegmentLength),
                    obstacleMask);

                if (drawDebug)
                    Debug.DrawRay(start, direction * distance, Color.red, debugDuration);

                // Keep issuing exactly resolution casts, but retain only the first
                // hit in path traversal order and the nearest hit on that segment.
                if (hitSegment >= 0) continue;

                float nearestOnSegment = float.PositiveInfinity;
                for (int hitIndex = 0; hitIndex < hitCount; hitIndex++)
                {
                    RaycastHit2D hit = hitBuffer[hitIndex];
                    if (hit.collider != null && hit.distance < nearestOnSegment)
                        nearestOnSegment = hit.distance;
                }

                if (float.IsPositiveInfinity(nearestOnSegment)) continue;
                hitSegment = segmentIndex;
                distanceIntoHitSegment = nearestOnSegment;
            }

            return hitSegment >= 0;
        }

        public static float GetFractionAtPathDistance(
            Vector3[] pathPoints,
            int resolution,
            int hitSegment,
            float distanceIntoHitSegment,
            float setback,
            out Vector3 exactPointWorld)
        {
            float distanceToHit = 0.0f;
            for (int segmentIndex = 0; segmentIndex < hitSegment; segmentIndex++)
            {
                distanceToHit += Vector3.Distance(
                    pathPoints[segmentIndex],
                    pathPoints[segmentIndex + 1]);
            }

            float hitSegmentLength = Vector3.Distance(
                pathPoints[hitSegment],
                pathPoints[hitSegment + 1]);
            distanceToHit += Mathf.Clamp(
                distanceIntoHitSegment,
                0.0f,
                hitSegmentLength);
            float targetDistance = Mathf.Max(0.0f, distanceToHit - setback);

            float traversed = 0.0f;
            for (int segmentIndex = 0; segmentIndex < resolution; segmentIndex++)
            {
                float segmentLength = Vector3.Distance(
                    pathPoints[segmentIndex],
                    pathPoints[segmentIndex + 1]);
                if (targetDistance <= traversed + segmentLength ||
                    segmentIndex == resolution - 1)
                {
                    float segmentFraction = segmentLength > MinimumSegmentLength
                        ? (targetDistance - traversed) / segmentLength
                        : 0.0f;
                    segmentFraction = Mathf.Clamp01(segmentFraction);
                    exactPointWorld = Vector3.LerpUnclamped(
                        pathPoints[segmentIndex],
                        pathPoints[segmentIndex + 1],
                        segmentFraction);
                    return Mathf.Clamp01(
                        (segmentIndex + segmentFraction) / resolution);
                }

                traversed += segmentLength;
            }

            exactPointWorld = pathPoints[resolution];
            return 1.0f;
        }
    }
}

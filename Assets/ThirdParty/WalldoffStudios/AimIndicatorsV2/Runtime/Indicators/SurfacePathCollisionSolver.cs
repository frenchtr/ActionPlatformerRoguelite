using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Allocation-free, per-indicator solver for obstacle casts that follow a sampled
    /// walkable-surface profile. Flat-path indicators keep their existing batched job
    /// path unless surface following is explicitly enabled.
    /// </summary>
    internal sealed class SurfacePathCollisionSolver
    {
        private const int HitBufferSize = 16;
        private const float DirectionEpsilon = 0.000001f;
        private const float MinimumWalkableNormalDot = 0.05f;

        private RaycastHit[] hitBuffer = new RaycastHit[HitBufferSize];

        private int RaycastAllNonAlloc(Vector3 origin, Vector3 direction,
            float distance, LayerMask mask)
        {
            // A full NonAlloc buffer contains an arbitrary subset, not necessarily
            // the nearest hits. Grow and retry before filtering owned colliders or
            // choosing a surface; retain the capacity for subsequent solves.
            while (true)
            {
                int count = Physics.RaycastNonAlloc(origin, direction, hitBuffer,
                    distance, mask, QueryTriggerInteraction.Ignore);
                if (count < hitBuffer.Length) return count;
                System.Array.Resize(ref hitBuffer, checked(hitBuffer.Length * 2));
            }
        }

        public bool TryCast(
            Transform owner,
            IndicatorSettings settings,
            Vector3 origin,
            Vector3 direction,
            float maxDistance,
            out float hitDistance,
            out Vector3 hitPoint,
            out Vector3 hitNormal,
            out Collider hitCollider)
        {
            hitDistance = Mathf.Max(0.0f, maxDistance);
            hitPoint = origin;
            hitNormal = Vector3.zero;
            hitCollider = null;

            if (maxDistance <= 0.0f) return false;

            Vector3 up = GetUp(owner);
            Vector3 planarDirection = Vector3.ProjectOnPlane(direction, up);
            if (planarDirection.sqrMagnitude <= DirectionEpsilon)
                return false;
            planarDirection.Normalize();

            int segmentCount = Mathf.Max(
                1,
                Mathf.CeilToInt(maxDistance / settings.SurfaceSampleDistance));
            Vector3 previousRawPoint = origin;
            bool previousHasSurface = TryProject(
                owner,
                settings,
                previousRawPoint,
                out Vector3 previousPathPoint,
                out _);
            if (previousHasSurface == false) previousPathPoint = previousRawPoint;

            float previousDistance = 0.0f;
            for (int segmentIndex = 1; segmentIndex <= segmentCount; segmentIndex++)
            {
                float pathDistance = maxDistance * segmentIndex / segmentCount;
                Vector3 rawPoint = origin + planarDirection * pathDistance;
                bool hasSurface = TryProject(
                    owner,
                    settings,
                    rawPoint,
                    out Vector3 pathPoint,
                    out _);
                if (hasSurface == false)
                {
                    // Continue from the last known elevation across a short gap rather
                    // than snapping back to the indicator's original horizontal plane.
                    pathPoint = previousPathPoint + (rawPoint - previousRawPoint);
                }

                Vector3 segment = pathPoint - previousPathPoint;
                float segmentLength = segment.magnitude;
                if (segmentLength > DirectionEpsilon && TryGetNearestObstacle(
                        owner,
                        settings,
                        previousPathPoint,
                        segment / segmentLength,
                        segmentLength,
                        out RaycastHit hit))
                {
                    float segmentFraction = Mathf.Clamp01(hit.distance / segmentLength);
                    hitDistance = Mathf.Lerp(
                        previousDistance,
                        pathDistance,
                        segmentFraction);
                    hitPoint = hit.point;
                    hitNormal = hit.normal;
                    hitCollider = hit.collider;
                    return true;
                }

                if (settings.DrawDebug)
                {
                    Debug.DrawLine(
                        previousPathPoint,
                        pathPoint,
                        Color.cyan,
                        settings.TimeBetweenRaycasts);
                }

                previousDistance = pathDistance;
                previousRawPoint = rawPoint;
                previousPathPoint = pathPoint;
            }

            hitPoint = previousPathPoint;
            return false;
        }

        public bool TryProject(
            Transform owner,
            IndicatorSettings settings,
            Vector3 point,
            out Vector3 surfacePoint,
            out Vector3 surfaceNormal)
        {
            surfacePoint = point;
            surfaceNormal = GetUp(owner);
            if (settings.SurfaceMask.value == 0) return false;

            Vector3 up = GetUp(owner);
            float probeDistance = settings.SurfaceProbeDistance;
            Vector3 probeOrigin = point + up * probeDistance;
            float castDistance = probeDistance * 2.0f;
            int hitCount = RaycastAllNonAlloc(
                probeOrigin,
                -up,
                castDistance,
                settings.SurfaceMask);

            float nearestDistance = float.PositiveInfinity;
            RaycastHit nearestHit = default;
            bool foundSurface = false;
            for (int hitIndex = 0; hitIndex < hitCount; hitIndex++)
            {
                RaycastHit candidate = hitBuffer[hitIndex];
                Collider collider = candidate.collider;
                if (collider == null || IsOwnedByIndicator(collider.transform, owner))
                    continue;

                int colliderLayer = 1 << collider.gameObject.layer;
                if ((settings.ObstacleMask.value & colliderLayer) != 0)
                    continue;
                if (Vector3.Dot(candidate.normal, up) < MinimumWalkableNormalDot)
                    continue;
                if (candidate.distance >= nearestDistance)
                    continue;

                nearestDistance = candidate.distance;
                nearestHit = candidate;
                foundSurface = true;
            }

            if (settings.DrawDebug)
            {
                Debug.DrawRay(
                    probeOrigin,
                    -up * castDistance,
                    foundSurface ? Color.yellow : Color.gray,
                    settings.TimeBetweenRaycasts);
            }

            if (foundSurface == false) return false;
            surfacePoint = nearestHit.point + up * settings.SurfaceRayOffset;
            surfaceNormal = nearestHit.normal;
            return true;
        }

        private bool TryGetNearestObstacle(
            Transform owner,
            IndicatorSettings settings,
            Vector3 origin,
            Vector3 direction,
            float distance,
            out RaycastHit nearestHit)
        {
            int hitCount = RaycastAllNonAlloc(
                origin,
                direction,
                distance,
                settings.ObstacleMask);

            float nearestDistance = float.PositiveInfinity;
            nearestHit = default;
            bool foundHit = false;
            for (int hitIndex = 0; hitIndex < hitCount; hitIndex++)
            {
                RaycastHit candidate = hitBuffer[hitIndex];
                if (candidate.collider == null ||
                    IsOwnedByIndicator(candidate.collider.transform, owner) ||
                    candidate.distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = candidate.distance;
                nearestHit = candidate;
                foundHit = true;
            }

            if (settings.DrawDebug)
            {
                Debug.DrawRay(
                    origin,
                    direction * distance,
                    foundHit ? Color.red : Color.cyan,
                    settings.TimeBetweenRaycasts);
            }

            return foundHit;
        }

        private static Vector3 GetUp(Transform owner)
        {
            return owner.up.sqrMagnitude <= DirectionEpsilon
                ? Vector3.up
                : owner.up.normalized;
        }

        private static bool IsOwnedByIndicator(Transform candidate, Transform owner)
        {
            if (candidate.IsChildOf(owner)) return true;

            for (Transform ancestor = owner; ancestor != null; ancestor = ancestor.parent)
            {
                if (candidate == ancestor) return true;
            }

            return false;
        }
    }
}

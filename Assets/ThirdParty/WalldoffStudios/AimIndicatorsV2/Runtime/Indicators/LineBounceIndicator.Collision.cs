using Unity.Jobs;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    public sealed partial class LineBounceIndicator
    {
        private bool TryGetNearestHit(
            Vector3 segmentStart,
            Vector3 direction,
            float maxDistance,
            float castNudge,
            out float nearestDistance,
            out Vector3 nearestNormal)
        {
            return Is2D
                ? TryGetNearestHit2D(
                    segmentStart,
                    direction,
                    maxDistance,
                    castNudge,
                    out nearestDistance,
                    out nearestNormal)
                : TryGetNearestHit3D(
                    segmentStart,
                    direction,
                    maxDistance,
                    castNudge,
                    out nearestDistance,
                    out nearestNormal);
        }

        private bool TryGetNearestHit3D(
            Vector3 segmentStart,
            Vector3 direction,
            float maxDistance,
            float castNudge,
            out float nearestDistance,
            out Vector3 nearestNormal)
        {
            if (UsesSurfaceFollowing)
            {
                return TryGetNearestSurfaceHit3D(
                    segmentStart,
                    direction,
                    maxDistance,
                    castNudge,
                    out nearestDistance,
                    out nearestNormal);
            }

            ResizeRaycastBuffers();
            GetRayBundle(
                direction,
                out Vector3 lateral,
                out float totalWidth,
                out float increment);

            Vector3 castCenter = segmentStart + direction * castNudge;
            float castDistance = Mathf.Max(MinimumSegmentLength, maxDistance - castNudge);
            Vector3 startOffset = lateral * (-totalWidth * 0.5f + increment * 0.5f);
            QueryParameters query = new QueryParameters(settings.ObstacleMask);

            for (int rayIndex = 0; rayIndex < settings.Raycasts; rayIndex++)
            {
                Vector3 origin = castCenter + startOffset + lateral * (increment * rayIndex);
                raycastCommands[rayIndex] =
                    new RaycastCommand(origin, direction, query, castDistance);
                lastRaycastCount++;

                if (settings.DrawDebug)
                {
                    Debug.DrawRay(
                        origin,
                        direction * castDistance,
                        Color.red,
                        settings.TimeBetweenRaycasts);
                }
            }

            JobHandle handle = RaycastCommand.ScheduleBatch(
                raycastCommands,
                raycastResults,
                8);
            handle.Complete();

            nearestDistance = maxDistance;
            nearestNormal = Vector3.zero;
            RaycastHit nearestHit = default;
            bool foundHit = false;
            for (int rayIndex = 0; rayIndex < settings.Raycasts; rayIndex++)
            {
                RaycastHit hit = raycastResults[rayIndex];
                float centerDistance = hit.distance + castNudge;
                if (hit.collider == null || centerDistance >= nearestDistance) continue;

                nearestDistance = centerDistance;
                nearestHit = hit;
                foundHit = true;
            }

            if (foundHit)
            {
                nearestNormal = ResolveCornerNormal3D(
                    nearestHit.collider,
                    nearestHit.point,
                    direction,
                    nearestHit.normal,
                    GetCornerProbeDistance(increment));
            }

            return foundHit;
        }

        private bool TryGetNearestSurfaceHit3D(
            Vector3 segmentStart,
            Vector3 direction,
            float maxDistance,
            float castNudge,
            out float nearestDistance,
            out Vector3 nearestNormal)
        {
            GetRayBundle(
                direction,
                out Vector3 lateral,
                out float totalWidth,
                out float increment);

            Vector3 planarDirection = Vector3.ProjectOnPlane(direction, transform.up);
            if (planarDirection.sqrMagnitude <=
                MinimumSegmentLength * MinimumSegmentLength)
            {
                planarDirection = transform.forward;
            }
            planarDirection.Normalize();

            Vector3 castCenter = segmentStart + planarDirection * castNudge;
            float castDistance = Mathf.Max(MinimumSegmentLength, maxDistance - castNudge);
            Vector3 startOffset = lateral * (-totalWidth * 0.5f + increment * 0.5f);
            nearestDistance = maxDistance;
            nearestNormal = Vector3.zero;
            Vector3 nearestHitPoint = Vector3.zero;
            Vector3 reportedNormal = Vector3.zero;
            Collider nearestCollider = null;
            bool foundHit = false;

            for (int rayIndex = 0; rayIndex < settings.Raycasts; rayIndex++)
            {
                Vector3 origin = castCenter + startOffset + lateral * (increment * rayIndex);
                bool rayHit = TryCastAlongSurface(
                    origin,
                    planarDirection,
                    castDistance,
                    out float surfaceHitDistance,
                    out Vector3 surfaceHitPoint,
                    out Vector3 surfaceHitNormal,
                    out Collider surfaceHitCollider);
                lastRaycastCount++;

                float centerDistance = surfaceHitDistance + castNudge;
                if (rayHit == false || centerDistance >= nearestDistance) continue;
                nearestDistance = centerDistance;
                nearestHitPoint = surfaceHitPoint;
                reportedNormal = surfaceHitNormal;
                nearestCollider = surfaceHitCollider;
                foundHit = true;
            }

            if (foundHit)
            {
                nearestNormal = ResolveCornerNormal3D(
                    nearestCollider,
                    nearestHitPoint,
                    planarDirection,
                    reportedNormal,
                    GetCornerProbeDistance(increment));
            }

            return foundHit;
        }

        private bool TryGetNearestHit2D(
            Vector3 segmentStart,
            Vector3 direction,
            float maxDistance,
            float castNudge,
            out float nearestDistance,
            out Vector3 nearestNormal)
        {
            GetRayBundle(
                direction,
                out Vector3 lateral,
                out float totalWidth,
                out float increment);

            Vector3 castCenter = segmentStart + direction * castNudge;
            float castDistance = Mathf.Max(MinimumSegmentLength, maxDistance - castNudge);
            Vector3 startOffset = lateral * (-totalWidth * 0.5f + increment * 0.5f);
            nearestDistance = maxDistance;
            nearestNormal = Vector3.zero;
            RaycastHit2D nearestHit = default;
            bool foundHit = false;

            for (int rayIndex = 0; rayIndex < settings.Raycasts; rayIndex++)
            {
                Vector3 origin = castCenter + startOffset + lateral * (increment * rayIndex);
                int hitCount = Physics2D.RaycastNonAlloc(
                    origin,
                    direction,
                    raycastHits2D,
                    castDistance,
                    settings.ObstacleMask);
                lastRaycastCount++;

                if (settings.DrawDebug)
                {
                    Debug.DrawRay(
                        origin,
                        direction * castDistance,
                        Color.red,
                        settings.TimeBetweenRaycasts);
                }

                for (int hitIndex = 0; hitIndex < hitCount; hitIndex++)
                {
                    RaycastHit2D hit = raycastHits2D[hitIndex];
                    float centerDistance = hit.distance + castNudge;
                    if (hit.collider == null || centerDistance >= nearestDistance) continue;

                    nearestDistance = centerDistance;
                    nearestHit = hit;
                    foundHit = true;
                }
            }

            if (foundHit)
            {
                nearestNormal = ResolveCornerNormal2D(
                    nearestHit.collider,
                    nearestHit.point,
                    direction,
                    nearestHit.normal,
                    GetCornerProbeDistance(increment));
            }

            return foundHit;
        }

        /// <summary>
        /// A ray that lands exactly on a sharp feature can alternate between either
        /// adjacent face normal as floating-point input changes. Resolve the normal
        /// from a point just before contact instead. On a face this is the original
        /// face normal; near a convex edge it rotates continuously around the edge.
        /// The probe spans half of one width-ray cell, matching the precision already
        /// represented by that ray rather than adding temporal filtering.
        /// </summary>
        private float GetCornerProbeDistance(float rayIncrement)
        {
            float contactOffset = Is2D
                ? Physics2D.defaultContactOffset
                : Physics.defaultContactOffset;
            return Mathf.Max(
                MinimumSegmentLength * 2.0f,
                contactOffset,
                rayIncrement * 0.5f);
        }

        private static Vector3 ResolveCornerNormal3D(
            Collider collider,
            Vector3 hitPoint,
            Vector3 incomingDirection,
            Vector3 reportedNormal,
            float probeDistance)
        {
            Vector3 probePoint = hitPoint - incomingDirection * probeDistance;
            Vector3 closestPoint = collider.ClosestPoint(probePoint);
            Vector3 featureNormal = probePoint - closestPoint;
            if (IsUsableCornerNormal(featureNormal, incomingDirection))
                return featureNormal.normalized;
            return reportedNormal;
        }

        private static Vector3 ResolveCornerNormal2D(
            Collider2D collider,
            Vector2 hitPoint,
            Vector3 incomingDirection,
            Vector2 reportedNormal,
            float probeDistance)
        {
            Vector2 direction = incomingDirection;
            Vector2 probePoint = hitPoint - direction * probeDistance;
            Vector2 featureNormal2D = probePoint - collider.ClosestPoint(probePoint);
            Vector3 featureNormal = featureNormal2D;
            if (IsUsableCornerNormal(featureNormal, incomingDirection))
                return featureNormal.normalized;
            return reportedNormal;
        }

        private static bool IsUsableCornerNormal(
            Vector3 candidate,
            Vector3 incomingDirection)
        {
            return candidate.sqrMagnitude >
                   MinimumSegmentLength * MinimumSegmentLength &&
                   Vector3.Dot(candidate.normalized, incomingDirection) < 0.0f;
        }

        private void GetRayBundle(
            Vector3 direction,
            out Vector3 lateral,
            out float totalWidth,
            out float increment)
        {
            Vector3 planeNormal = Is2D ? transform.forward : transform.up;
            lateral = Vector3.Cross(planeNormal, direction);
            if (lateral.sqrMagnitude <= MinimumSegmentLength * MinimumSegmentLength)
                lateral = transform.right;
            lateral.Normalize();

            totalWidth = Mathf.Max(0.01f, settings.MeshWidth - settings.EdgePadding);
            increment = totalWidth / settings.Raycasts;
        }

        private void AppendSolvedPoint(Vector3 point)
        {
            if (solvedPointCount >= solvedWorldPoints.Length)
            {
                throw new System.InvalidOperationException(
                    "The line-bounce solve exceeded its configured point capacity.");
            }
            solvedWorldPoints[solvedPointCount++] = point;
        }

    }
}

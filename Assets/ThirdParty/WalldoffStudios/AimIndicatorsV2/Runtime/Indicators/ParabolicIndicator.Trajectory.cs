using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    public partial class ParabolicIndicator
    {
        private void UpdateTargetPos(float aimMagnitude)
        {
            Transform endPointTarget = settings.EndPointTarget;
            float power = Mathf.Clamp(aimMagnitude, 0.1f, 1.0f);
            Vector3 localTarget = transform.InverseTransformPoint(
                endPointTarget.position);
            if (Is2D)
            {
                localTarget.y = settings.Range * power;
                localTarget.z = 0.0f;
            }
            else
            {
                if (targetConfigurationTracked && configuredIs2D)
                {
                    // Local Y is forward in 2D but height in 3D. Restore the height
                    // that was present before entering 2D instead of retaining the
                    // rejected 2D forward coordinate as a vertical offset.
                    localTarget.y = hasStored3DTargetHeight
                        ? stored3DTargetHeight
                        : 0.0f;
                }
                localTarget.z = settings.Range * power;
            }

            endPointTarget.position = transform.TransformPoint(localTarget);
            TrackTargetConfiguration();
        }

        private void NormalizeDefaultTargetFor2D()
        {
            if (Is2D == false) return;

            Transform endPointTarget = settings.EndPointTarget;
            Vector3 localTarget = transform.InverseTransformPoint(
                endPointTarget.position);
            bool usesLegacyDefaultAxis =
                Mathf.Abs(localTarget.x) <= MinimumDistance &&
                Mathf.Abs(localTarget.y) <= MinimumDistance &&
                Mathf.Abs(localTarget.z - settings.Range) <= 0.001f;
            if (usesLegacyDefaultAxis == false) return;

            stored3DTargetHeight = localTarget.y;
            hasStored3DTargetHeight = true;
            localTarget = Vector3.up * settings.Range;
            endPointTarget.position = transform.TransformPoint(localTarget);
        }

        private void UpdateTargetForConfigurationChange()
        {
            if (targetConfigurationTracked == false)
            {
                NormalizeDefaultTargetFor2D();
                TrackTargetConfiguration();
                return;
            }

            if (configuredIs2D != Is2D ||
                Mathf.Approximately(configuredRange, settings.Range) == false)
            {
                if (configuredIs2D == false && Is2D)
                    StoreCurrent3DTargetHeight();
                UpdateTargetPos(currentAimMagnitude);
            }
            else
            {
                TrackTargetConfiguration();
            }
        }

        private void TrackTargetConfiguration()
        {
            if (Is2D == false) StoreCurrent3DTargetHeight();
            configuredRange = settings.Range;
            configuredIs2D = Is2D;
            targetConfigurationTracked = true;
        }

        private void StoreCurrent3DTargetHeight()
        {
            stored3DTargetHeight = transform.InverseTransformPoint(
                settings.EndPointTarget.position).y;
            hasStored3DTargetHeight = true;
        }

        private Vector3 CalculateTargetLocal(Vector3 worldTarget)
        {
            Vector3 targetLocal = transform.InverseTransformPoint(worldTarget);
            if (Is2D) targetLocal.z = 0.0f;
            if (IsFinite(targetLocal)) return targetLocal;

            return Is2D
                ? Vector3.up * settings.Range
                : Vector3.forward * settings.Range;
        }

        /// <summary>
        /// Picks the local-space apex for the current aim. Ballistic path geometry
        /// depends on the apex and endpoint, not gravity magnitude, so this form is
        /// finite even when Physics.gravity is zero, inverted, NaN, or infinite.
        /// </summary>
        private float GetPathHeight(Vector3 targetLocal)
        {
            float planarDistance = Is2D
                ? Mathf.Abs(targetLocal.y)
                : new Vector2(targetLocal.x, targetLocal.z).magnitude;
            float axisEnd = Is2D ? targetLocal.x : targetLocal.y;
            float height = settings.AdaptiveHeight
                ? Mathf.Clamp(
                    planarDistance * settings.HeightPerDistance,
                    settings.MinHeight,
                    settings.MaxHeight)
                : settings.Height;

            if (IsFinite(height) == false) height = 1.0f;
            return Mathf.Max(0.01f, height, axisEnd + 0.5f);
        }

        private void ConfigureTrajectory(Vector3 targetLocal)
        {
            trajectoryArcAxisLocal = Is2D ? Vector3.right : Vector3.up;
            trajectoryAxisEnd = Vector3.Dot(targetLocal, trajectoryArcAxisLocal);
            trajectoryPlanarEndLocal =
                targetLocal - trajectoryArcAxisLocal * trajectoryAxisEnd;
            if (Is2D) trajectoryPlanarEndLocal.z = 0.0f;

            float height = GetPathHeight(targetLocal);
            float radicand = Mathf.Max(0.0f, height * (height - trajectoryAxisEnd));
            trajectoryArcCoefficient =
                2.0f * height - trajectoryAxisEnd + 2.0f * Mathf.Sqrt(radicand);
            if (IsFinite(trajectoryArcCoefficient) == false)
                trajectoryArcCoefficient = Mathf.Max(0.04f, height * 4.0f);
        }

        private void RecomputePath()
        {
            Transform endPointTarget = settings.EndPointTarget;
            groundHitDetected = false;
            lastGroundHit = default;

            Vector3 targetLocal = CalculateTargetLocal(
                endPointTarget.position);
            resolvedEndPointLocal = targetLocal;
            bool canExtend = settings.ExtendToGround && Is2D == false;
            if (canExtend && TryFindGroundBelowNominalTarget(
                    out RaycastHit directGroundHit,
                    out Vector3 directGroundEndPointLocal))
            {
                targetLocal = directGroundEndPointLocal;
                resolvedEndPointLocal = directGroundEndPointLocal;
                groundHitDetected = true;
                lastGroundHit = directGroundHit;
            }

            ConfigureTrajectory(targetLocal);
            resolvedPathParameter = 1.0f;
            resolvedPathEndPointLocal = targetLocal;

            if (canExtend && groundHitDetected == false)
            {
                ResolveDescendingExtension(
                    ref resolvedPathParameter,
                    ref resolvedPathEndPointLocal);
                resolvedEndPointLocal = resolvedPathEndPointLocal;
            }

            hasResolvedEndPoint = true;
            resolvedTangentLocal = EvaluateTangentLocal(resolvedPathParameter);
            if (UsesDecal)
            {
                ConfigureParabolicProjector(resolvedPathEndPointLocal);
                return;
            }

            PopulateRibbonPoints();
            SetVertPoints();
        }

        private bool TryFindGroundBelowNominalTarget(
            out RaycastHit hit,
            out Vector3 groundEndPointLocal)
        {
            Transform endPointTarget = settings.EndPointTarget;
            hit = default;
            groundEndPointLocal = CalculateTargetLocal(
                endPointTarget.position);
            if (settings.GroundMask.value == 0) return false;

            Vector3 worldUp = Vector3.up;
            float startLift = Mathf.Clamp(settings.MeshWidth * 0.05f, 0.05f, 0.5f);
            Vector3 castStart = endPointTarget.position + worldUp * startLift;
            float castDistance = settings.GroundProbeDistance + startLift;

            if (settings.DrawDebug)
            {
                Debug.DrawRay(
                    castStart,
                    -worldUp * castDistance,
                    Color.green,
                    settings.TimeBetweenRaycasts);
            }

            if (Physics.Raycast(
                    castStart,
                    -worldUp,
                    out hit,
                    castDistance,
                    settings.GroundMask,
                    QueryTriggerInteraction.Ignore) == false)
            {
                return false;
            }

            if (hit.point.y > endPointTarget.position.y + GroundHeightTolerance)
                return false;

            Vector3 nominalTargetLocal = CalculateTargetLocal(
                endPointTarget.position);
            float maximumDistance = Mathf.Max(
                settings.MaxTotalRange,
                nominalTargetLocal.magnitude);
            groundEndPointLocal = CalculateTargetLocal(hit.point);
            if (groundEndPointLocal.magnitude >
                maximumDistance + GroundHeightTolerance)
            {
                return false;
            }
            return true;
        }

        private void ResolveDescendingExtension(
            ref float finalParameter,
            ref Vector3 finalLocalPoint)
        {
            float nominalDistance = EvaluateRenderLocal(1.0f).magnitude;
            float maximumDistance = Mathf.Max(settings.MaxTotalRange, nominalDistance);
            if (maximumDistance <= nominalDistance + MinimumDistance) return;

            if (TryFindParameterAtDistance(
                    maximumDistance,
                    out float capParameter) == false)
            {
                return;
            }

            float previousParameter = 1.0f;
            Vector3 previousLocal = EvaluateRenderLocal(previousParameter);
            int resolution = settings.GroundCheckResolution;
            for (int step = 1; step <= resolution; step++)
            {
                float currentParameter = Mathf.Lerp(
                    1.0f,
                    capParameter,
                    (float)step / resolution);
                Vector3 currentLocal = EvaluateRenderLocal(currentParameter);

                if (TryCastGroundSegment(
                        previousLocal,
                        currentLocal,
                        out RaycastHit hit,
                        out float hitFraction))
                {
                    finalParameter = Mathf.Lerp(
                        previousParameter,
                        currentParameter,
                        hitFraction);
                    finalLocalPoint = transform.InverseTransformPoint(hit.point);
                    groundHitDetected = true;
                    lastGroundHit = hit;
                    return;
                }

                previousParameter = currentParameter;
                previousLocal = currentLocal;
            }

            finalParameter = capParameter;
            finalLocalPoint = EvaluateRenderLocal(capParameter);
        }

        private bool TryFindParameterAtDistance(
            float targetDistance,
            out float parameter)
        {
            float lower = 1.0f;
            float upper = 1.25f;
            float previousDistance = EvaluateRenderLocal(lower).magnitude;
            bool foundUpper = false;

            for (int iteration = 0;
                 iteration < MaximumParameterSearchIterations;
                 iteration++)
            {
                float upperDistance = EvaluateRenderLocal(upper).magnitude;
                if (IsFinite(upperDistance) == false)
                {
                    parameter = lower;
                    return false;
                }
                if (upperDistance >= targetDistance)
                {
                    foundUpper = true;
                    break;
                }
                if (upperDistance <= previousDistance + MinimumDistance && upper > 16.0f)
                {
                    parameter = lower;
                    return false;
                }

                previousDistance = upperDistance;
                upper = 1.0f + (upper - 1.0f) * 2.0f;
            }

            if (foundUpper == false)
            {
                parameter = lower;
                return false;
            }

            for (int iteration = 0; iteration < 16; iteration++)
            {
                float middle = (lower + upper) * 0.5f;
                if (EvaluateRenderLocal(middle).magnitude < targetDistance)
                    lower = middle;
                else
                    upper = middle;
            }

            parameter = upper;
            return true;
        }

        private bool TryCastGroundSegment(
            Vector3 startLocal,
            Vector3 endLocal,
            out RaycastHit hit,
            out float hitFraction)
        {
            hit = default;
            hitFraction = 0.0f;
            if (settings.GroundMask.value == 0) return false;

            Vector3 start = transform.TransformPoint(startLocal);
            Vector3 end = transform.TransformPoint(endLocal);
            Vector3 segment = end - start;
            float distance = segment.magnitude;
            if (distance <= MinimumDistance) return false;

            if (settings.DrawDebug)
            {
                Debug.DrawRay(
                    start,
                    segment,
                    Color.green,
                    settings.TimeBetweenRaycasts);
            }

            if (Physics.Raycast(
                    start,
                    segment / distance,
                    out hit,
                    distance,
                    settings.GroundMask,
                    QueryTriggerInteraction.Ignore) == false)
            {
                return false;
            }

            hitFraction = Mathf.Clamp01(hit.distance / distance);
            return true;
        }

    }
}

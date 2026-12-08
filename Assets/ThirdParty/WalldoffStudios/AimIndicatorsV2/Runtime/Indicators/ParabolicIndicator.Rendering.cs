using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WalldoffStudios.AimIndicatorsV2
{
    public partial class ParabolicIndicator
    {
        private Vector3 EvaluateRenderLocal(float parameter)
        {
            float axis = trajectoryAxisEnd * parameter +
                         trajectoryArcCoefficient * parameter * (1.0f - parameter);
            Vector3 point = trajectoryPlanarEndLocal * parameter +
                            trajectoryArcAxisLocal * axis;
            if (Is2D) point.z = 0.0f;
            return point;
        }

        private Vector3 EvaluateTangentLocal(float parameter)
        {
            Vector3 tangent = trajectoryPlanarEndLocal +
                              trajectoryArcAxisLocal *
                              (trajectoryAxisEnd +
                               trajectoryArcCoefficient * (1.0f - 2.0f * parameter));
            if (Is2D) tangent.z = 0.0f;
            return tangent;
        }

        private void PopulateRibbonPoints()
        {
            for (int pairIndex = 0; pairIndex < pairCount; pairIndex++)
            {
                float fraction = (float)pairIndex / (pairCount - 1);
                Vector3 center = EvaluateRenderLocal(
                    resolvedPathParameter * fraction);
                if (pairIndex == pairCount - 1)
                    center = resolvedPathEndPointLocal;
                if (Is2D) center.z = 0.0f;
                pathCenters[pairIndex] = center;
            }

            float halfWidth = settings.MeshWidth * 0.5f;
            for (int pairIndex = 0; pairIndex < pairCount; pairIndex++)
            {
                Vector3 tangent;
                if (pairIndex == 0)
                    tangent = pathCenters[1] - pathCenters[0];
                else if (pairIndex == pairCount - 1)
                    tangent = pathCenters[pairIndex] - pathCenters[pairIndex - 1];
                else
                    tangent = pathCenters[pairIndex + 1] - pathCenters[pairIndex - 1];

                if (tangent.sqrMagnitude <= MinimumDistance * MinimumDistance)
                {
                    float fraction = (float)pairIndex / (pairCount - 1);
                    tangent = EvaluateTangentLocal(resolvedPathParameter * fraction);
                }
                tangent.Normalize();

                Vector3 normal = Is2D
                    ? new Vector3(-tangent.y, tangent.x, 0.0f)
                    : Vector3.Cross(Vector3.up, tangent);
                if (normal.sqrMagnitude <= MinimumDistance * MinimumDistance)
                    normal = Vector3.right;
                normal.Normalize();

                int left = pairIndex * 2;
                vertPoints[left] = pathCenters[pairIndex] - normal * halfWidth;
                vertPoints[left + 1] = pathCenters[pairIndex] + normal * halfWidth;
            }

            resolvedTangentLocal = pairCount > 1
                ? pathCenters[pairCount - 1] - pathCenters[pairCount - 2]
                : EvaluateTangentLocal(resolvedPathParameter);
        }

        private void ConfigureParabolicProjector(Vector3 localEndPoint)
        {
            Vector2 planarEnd = new Vector2(localEndPoint.x, localEndPoint.z);
            float length = Mathf.Max(0.01f, planarEnd.magnitude);
            ConfigureDecalProjector(
                settings.MeshWidth,
                length,
                new Vector2(0.0f, length * 0.5f));

            if (planarEnd.sqrMagnitude > MinimumDistance)
            {
                DecalProjector projector = DecalProjector;
                float yaw = Mathf.Atan2(planarEnd.x, planarEnd.y) * Mathf.Rad2Deg;
                projector.transform.localPosition = Vector3.zero;
                projector.transform.localRotation =
                    Quaternion.Euler(0.0f, yaw, 0.0f) *
                    Quaternion.Euler(90.0f, 0.0f, 0.0f);
            }

            SetRenderFloat(IndicatorShape, 4.0f);
            SetRenderFloat(
                PathScale,
                Mathf.Max(1.0f, length * settings.TextureTiling));
        }

        private float CalculatePathLength()
        {
            float length = 0.0f;
            for (int i = 1; i < pathCenters.Length; i++)
                length += Vector3.Distance(pathCenters[i - 1], pathCenters[i]);
            return length;
        }

        private void SetVertPoints()
        {
            UpdateMeshBounds();

            // Unity fixes an MPB array's capacity on first assignment. Reserve the
            // shader's complete 800-vector capacity after geometry rebuilds so later
            // point increases cannot truncate or clear other per-renderer values.
            SetRenderVectorArrayWithCapacity(
                VertPoints,
                vertPoints,
                shaderVertPoints,
                ref reserveShaderVertexCapacity);
            SetRenderFloat(
                PathScale,
                Mathf.Max(1.0f, CalculatePathLength() * settings.TextureTiling));
        }

        private void UpdateMeshBounds()
        {
            Mesh mesh = meshFilter.sharedMesh;
            Vector3 first = vertPoints[0];
            var bounds = new Bounds(first, Vector3.zero);
            for (int i = 1; i < vertPoints.Length; i++)
                bounds.Encapsulate((Vector3)vertPoints[i]);
            bounds.Expand(0.1f);
            mesh.bounds = bounds;
        }

        private static bool IsFinite(float value)
        {
            return float.IsNaN(value) == false && float.IsInfinity(value) == false;
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Allocation-free updater for a planar polyline ribbon. Joint widths use a
    /// clamped miter so sharp reflections cannot create unbounded spikes.
    /// </summary>
    internal sealed class PolylineRibbonMesh
    {
        private const float DirectionEpsilon = 0.000001f;
        private const float MaximumMiterScale = 4.0f;

        private readonly Vector3[] vertices;
        private readonly Vector2[] uvs;
        private readonly int[] triangles;
        private readonly float[] cumulativeLengths;
        private readonly bool[] rowStartsSegment;

        public Mesh Mesh { get; }

        public PolylineRibbonMesh(int maxPointCount, string meshName)
        {
            maxPointCount = Mathf.Max(2, maxPointCount);
            // Sharp reflections emit two rows at the same joint (see Update), so
            // reserve up to two rows per point.
            vertices = new Vector3[maxPointCount * 4];
            uvs = new Vector2[maxPointCount * 4];
            triangles = new int[(maxPointCount * 2 - 1) * 6];
            cumulativeLengths = new float[maxPointCount];
            rowStartsSegment = new bool[maxPointCount * 2];

            Mesh = new Mesh { name = meshName };
            Mesh.MarkDynamic();
        }

        public void Update(
            Vector3[] points,
            int pointCount,
            float width,
            Vector3 planeNormal,
            float tipLength = 0.0f,
            float tipUvStart = 1.0f)
        {
            float halfWidth = Mathf.Max(0.005f, width * 0.5f);
            planeNormal = planeNormal.sqrMagnitude > DirectionEpsilon
                ? planeNormal.normalized
                : Vector3.up;

            cumulativeLengths[0] = 0.0f;
            for (int i = 1; i < pointCount; i++)
            {
                cumulativeLengths[i] = cumulativeLengths[i - 1] +
                                       Vector3.Distance(points[i - 1], points[i]);
            }

            float totalLength = Mathf.Max(cumulativeLengths[pointCount - 1], 0.0001f);
            Vector3 fallbackSide = GetSide(
                points[1] - points[0],
                planeNormal,
                Vector3.right);

            int rowCount = 0;
            for (int pointIndex = 0; pointIndex < pointCount; pointIndex++)
            {
                // The body maps to [0, tipUvStart] and the last tipLength units map to
                // [tipUvStart, 1], so the arrow/tip artwork keeps its proportions
                // regardless of the total path length (matches the straight line mesh).
                float pathUv;
                float tip = Mathf.Clamp(tipLength, 0.0f, totalLength);
                float bodyLength = totalLength - tip;
                float distance = cumulativeLengths[pointIndex];
                if (tip <= 0.0001f || tipUvStart >= 1.0f)
                    pathUv = distance / totalLength;
                else if (distance <= bodyLength)
                    pathUv = bodyLength > 0.0001f ? tipUvStart * distance / bodyLength : 0.0f;
                else
                    pathUv = tipUvStart + (1.0f - tipUvStart) * (distance - bodyLength) / tip;

                if (pointIndex == 0 || pointIndex == pointCount - 1)
                {
                    Vector3 direction = pointIndex == 0
                        ? points[1] - points[0]
                        : points[pointIndex] - points[pointIndex - 1];
                    Vector3 side = GetSide(direction, planeNormal, fallbackSide);
                    fallbackSide = side;
                    WriteRow(ref rowCount, points[pointIndex], side, halfWidth, pathUv);
                    continue;
                }

                Vector3 incoming = points[pointIndex] - points[pointIndex - 1];
                Vector3 outgoing = points[pointIndex + 1] - points[pointIndex];
                Vector3 incomingSide = GetSide(incoming, planeNormal, fallbackSide);
                Vector3 outgoingSide = GetSide(outgoing, planeNormal, incomingSide);
                float turn = Vector3.Dot(incomingSide, outgoingSide);

                if (turn < SharpJointCosine)
                {
                    // Sharp reflection: a miter would collapse or twist the strip and
                    // make the segments look thinner. End the incoming segment and
                    // start the outgoing one with their own full-width rows, and do
                    // not bridge them, so each segment stays a clean rectangle.
                    WriteRow(ref rowCount, points[pointIndex], incomingSide, halfWidth, pathUv);
                    WriteRow(ref rowCount, points[pointIndex], outgoingSide, halfWidth, pathUv);
                    rowStartsSegment[rowCount - 1] = true;
                    fallbackSide = outgoingSide;
                    continue;
                }

                Vector3 miter = (incomingSide + outgoingSide).normalized;
                float denominator = Mathf.Abs(Vector3.Dot(miter, outgoingSide));
                float sideScale = Mathf.Min(
                    halfWidth / Mathf.Max(denominator, 0.25f),
                    halfWidth * MaximumMiterScale);
                fallbackSide = miter;
                WriteRow(ref rowCount, points[pointIndex], miter, sideScale, pathUv);
            }

            int segmentCount = 0;
            for (int rowIndex = 0; rowIndex < rowCount - 1; rowIndex++)
            {
                if (rowStartsSegment[rowIndex + 1]) continue;  // gap between split rows
                int vertexIndex = rowIndex * 2;
                int triangleIndex = segmentCount * 6;
                segmentCount++;
                triangles[triangleIndex] = vertexIndex;
                triangles[triangleIndex + 1] = vertexIndex + 2;
                triangles[triangleIndex + 2] = vertexIndex + 1;
                triangles[triangleIndex + 3] = vertexIndex + 1;
                triangles[triangleIndex + 4] = vertexIndex + 2;
                triangles[triangleIndex + 5] = vertexIndex + 3;
            }

            int vertexCount = rowCount * 2;
            int indexCount = segmentCount * 6;
            const MeshUpdateFlags flags =
                MeshUpdateFlags.DontRecalculateBounds |
                MeshUpdateFlags.DontValidateIndices;

            Mesh.Clear(false);
            Mesh.SetVertices(vertices, 0, vertexCount, flags);
            Mesh.SetUVs(0, uvs, 0, vertexCount, flags);
            Mesh.SetIndices(
                triangles,
                0,
                indexCount,
                MeshTopology.Triangles,
                0,
                false);
            Mesh.bounds = CalculateBounds(vertexCount, planeNormal);
        }

        // Joints turning more than ~45 degrees are split instead of mitered.
        private const float SharpJointCosine = 0.7f;

        private void WriteRow(ref int rowCount, Vector3 point, Vector3 side, float scale, float pathUv)
        {
            rowStartsSegment[rowCount] = false;
            int vertexIndex = rowCount * 2;
            vertices[vertexIndex] = point - side * scale;
            vertices[vertexIndex + 1] = point + side * scale;
            uvs[vertexIndex] = new Vector2(0.0f, pathUv);
            uvs[vertexIndex + 1] = new Vector2(1.0f, pathUv);
            rowCount++;
        }

        private Bounds CalculateBounds(int vertexCount, Vector3 planeNormal)
        {
            Bounds bounds = new Bounds(vertices[0], Vector3.zero);
            for (int i = 1; i < vertexCount; i++) bounds.Encapsulate(vertices[i]);

            Vector3 size = bounds.size;
            size.x = Mathf.Max(size.x, 0.01f);
            size.y = Mathf.Max(size.y, 0.01f);
            size.z = Mathf.Max(size.z, 0.01f);
            size += new Vector3(
                Mathf.Abs(planeNormal.x),
                Mathf.Abs(planeNormal.y),
                Mathf.Abs(planeNormal.z)) * 0.02f;
            bounds.size = size;
            return bounds;
        }

        private static Vector3 GetSide(
            Vector3 direction,
            Vector3 planeNormal,
            Vector3 fallback)
        {
            if (direction.sqrMagnitude <= DirectionEpsilon) return fallback;

            Vector3 side = Vector3.Cross(planeNormal, direction.normalized);
            return side.sqrMagnitude > DirectionEpsilon ? side.normalized : fallback;
        }
    }
}

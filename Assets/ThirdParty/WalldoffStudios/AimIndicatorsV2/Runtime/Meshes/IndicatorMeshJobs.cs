using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Fills uv/settings data for the cone ring vertices.
    /// Vertex positions are fully computed in the shader from the vertex index,
    /// so the mesh itself only stores indices (settings.w) and a ring flag (settings.x).
    /// </summary>
    public struct ConeMeshJob : IJobParallelFor
    {
        public int ringVertexCount;

        [WriteOnly] public NativeArray<Vector2> uvs;
        [WriteOnly] public NativeArray<Vector4> settings;

        public void Execute(int index)
        {
            float uvX = ringVertexCount > 1 ? (float)index / (ringVertexCount - 1) : 0.0f;
            uvs[index] = new Vector2(uvX, 1.0f);
            settings[index] = new Vector4(1.0f, 0.0f, 0.0f, index);
        }
    }

    public struct ConeTriangleJob : IJobParallelFor
    {
        [NativeDisableParallelForRestriction]
        [WriteOnly] public NativeArray<int> triangles;

        public void Execute(int index)
        {
            triangles[index * 3] = 0;
            triangles[index * 3 + 1] = index + 1;
            triangles[index * 3 + 2] = index + 2;
        }
    }

    /// <summary>
    /// Fills uv/settings data for the parabolic strip. The strip has a fixed
    /// amount of vertex pairs evenly distributed along the path (uv.y 0..1),
    /// which lets the curve stretch to any length without rebuilding the mesh.
    /// </summary>
    public struct ParabolicMeshJob : IJobParallelFor
    {
        public int pairCount;
        public float meshWidth;

        [NativeDisableParallelForRestriction]
        [WriteOnly] public NativeArray<Vector3> vertices;
        [NativeDisableParallelForRestriction]
        [WriteOnly] public NativeArray<Vector2> uvs;
        [NativeDisableParallelForRestriction]
        [WriteOnly] public NativeArray<Vector4> settings;

        public void Execute(int pairIndex)
        {
            float pathFraction = (float)pairIndex / (pairCount - 1);
            int left = pairIndex * 2;
            int right = left + 1;

            vertices[left] = new Vector3(meshWidth * -0.5f, 0.0f, 0.0f);
            vertices[right] = new Vector3(meshWidth * 0.5f, 0.0f, 0.0f);

            uvs[left] = new Vector2(0.0f, pathFraction);
            uvs[right] = new Vector2(1.0f, pathFraction);

            settings[left] = new Vector4(1.0f, 0.0f, 1.0f, left);
            settings[right] = new Vector4(1.0f, 0.0f, 1.0f, right);
        }
    }

    public struct ParabolicTriangleJob : IJobParallelFor
    {
        [NativeDisableParallelForRestriction]
        [WriteOnly] public NativeArray<int> triangles;

        public void Execute(int quadIndex)
        {
            int vert = quadIndex * 2;
            int tri = quadIndex * 6;

            triangles[tri] = vert;
            triangles[tri + 1] = vert + 2;
            triangles[tri + 2] = vert + 1;
            triangles[tri + 3] = vert + 1;
            triangles[tri + 4] = vert + 2;
            triangles[tri + 5] = vert + 3;
        }
    }

    /// <summary>
    /// Legacy lower-level forward-only ballistic sampler retained for source
    /// compatibility. <see cref="ParabolicIndicator"/> now samples its complete
    /// lateral local-space endpoint directly so transformed and 2D paths remain
    /// exact; new code should normally use the indicator API.
    /// </summary>
    public struct ParabolicPathJob : IJobParallelFor
    {
        public int pairCount;
        public float velocity;
        public float angle;
        public float totalTime;
        public float gravity;
        public float meshWidth;

        [NativeDisableParallelForRestriction]
        [WriteOnly] public NativeArray<Vector4> points;

        public void Execute(int pairIndex)
        {
            float time = totalTime * ((float)pairIndex / (pairCount - 1));

            float x = velocity * time * Mathf.Cos(angle);
            float y = velocity * time * Mathf.Sin(angle) - 0.5f * -gravity * time * time;

            int left = pairIndex * 2;
            points[left] = new Vector4(meshWidth * -0.5f, y, x, 0.0f);
            points[left + 1] = new Vector4(meshWidth * 0.5f, y, x, 0.0f);
        }
    }
}

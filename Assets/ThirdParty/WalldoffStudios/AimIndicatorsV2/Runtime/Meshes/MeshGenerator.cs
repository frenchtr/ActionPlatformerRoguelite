using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    public static class MeshGenerator
    {
        #region Cone Mesh

        /// <summary>
        /// Builds the cone mesh with the job system. The mesh only contains
        /// vertex indices, all directions are computed in the vertex shader from
        /// _FOV, which is what allows changing the FOV at runtime without ever
        /// rebuilding the mesh.
        /// </summary>
        public static void CreateConeMesh(int raycasts, float range, MeshFilter meshFilter)
        {
            int ringVertexCount = raycasts + 1;
            int vertexCount = ringVertexCount + 1;

            var uvs = new NativeArray<Vector2>(ringVertexCount, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            var settings = new NativeArray<Vector4>(ringVertexCount, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            var triangles = new NativeArray<int>((ringVertexCount - 1) * 3, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);

            var meshJob = new ConeMeshJob
            {
                ringVertexCount = ringVertexCount,
                uvs = uvs,
                settings = settings
            };
            var triangleJob = new ConeTriangleJob { triangles = triangles };

            JobHandle meshHandle = meshJob.Schedule(ringVertexCount, 64);
            JobHandle triangleHandle = triangleJob.Schedule(ringVertexCount - 1, 64);
            JobHandle.CombineDependencies(meshHandle, triangleHandle).Complete();

            var vertices = new Vector3[vertexCount];
            var fullUvs = new Vector2[vertexCount];
            var fullSettings = new Vector4[vertexCount];

            fullUvs[0] = new Vector2(0.5f, 0.0f);
            fullSettings[0] = Vector4.zero;

            for (int i = 0; i < ringVertexCount; i++)
            {
                fullUvs[i + 1] = uvs[i];
                fullSettings[i + 1] = settings[i];
            }

            var fanTriangles = new int[triangles.Length];
            triangles.CopyTo(fanTriangles);

            Mesh mesh = new Mesh
            {
                name = "Cone Indicator",
                vertices = vertices,
                uv = fullUvs,
                triangles = fanTriangles,
                bounds = new Bounds(Vector3.zero, Vector3.one * (range * 2.0f))
            };
            mesh.SetUVs(1, fullSettings);

            uvs.Dispose();
            settings.Dispose();
            triangles.Dispose();

            meshFilter.sharedMesh = mesh;
        }

        public static Vector3 DirectionFromAngle3D(float angleDegrees)
        {
            float radians = angleDegrees * Mathf.Deg2Rad;

            Vector3 direction;
            direction.x = Mathf.Sin(radians);
            direction.y = 0.0f;
            direction.z = Mathf.Cos(radians);

            return direction;
        }

        public static Vector3 DirectionFromAngle2D(float angleDegrees)
        {
            angleDegrees = 90.0f - angleDegrees;
            float radians = angleDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0);
        }

        #endregion Cone Mesh

        #region Line Mesh

        public static void CreateLineMesh(float lineWidth, float range, bool is2D, MeshFilter meshFilter)
        {
            Mesh mesh = new Mesh
            {
                vertices = GetLineVertices(lineWidth, range, is2D),
                uv = GetLineUVs(),
                triangles = GetLineTriangles(),
                name = "Line Indicator",
                bounds = new Bounds(Vector3.zero, Vector3.one * (range * 2.0f))
            };
            mesh.SetUVs(1, GetMeshSettings(6));
            meshFilter.sharedMesh = mesh;
        }

        private static Vector3[] GetLineVertices(float lineWidth, float range, bool is2D)
        {
            Vector3[] vertices;
            if (is2D == true)
            {
                vertices = new[]
                {
                    new Vector3(lineWidth * -0.5f, 0.0f, 0.0f),
                    new Vector3(lineWidth * 0.5f, 0.0f, 0.0f),
                    new Vector3(lineWidth * -0.5f, range - lineWidth, 0.0f),
                    new Vector3(lineWidth * 0.5f, range - lineWidth, 0.0f),
                    new Vector3(lineWidth * -0.5f, range, 0.0f),
                    new Vector3(lineWidth * 0.5f, range, 0.0f),
                };
            }
            else
            {
                vertices = new[]
                {
                    new Vector3(lineWidth * -0.5f, 0.0f, 0.0f),
                    new Vector3(lineWidth * 0.5f, 0.0f, 0.0f),
                    new Vector3(lineWidth * -0.5f, 0.0f, range - lineWidth),
                    new Vector3(lineWidth * 0.5f, 0.0f, range - lineWidth),
                    new Vector3(lineWidth * -0.5f, 0.0f, range),
                    new Vector3(lineWidth * 0.5f, 0.0f, range),
                };
            }

            return vertices;
        }

        private static Vector2[] GetLineUVs()
        {
            Vector2[] uvs =
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(1.0f, 0.0f),
                new Vector2(0.0f, 0.75f),
                new Vector2(1.0f, 0.75f),
                new Vector2(0.0f, 1.0f),
                new Vector2(1.0f, 1.0f),
            };

            return uvs;
        }

        private static int[] GetLineTriangles()
        {
            int[] triangles = { 0, 2, 1, 1, 2, 3, 4, 3, 2, 3, 4, 5 };
            return triangles;
        }

        #endregion Line Mesh

        #region Parabolic Mesh

        /// <summary>
        /// Builds a parabolic strip with a fixed amount of vertex pairs using the
        /// job system. The pairs are distributed evenly along the path (uv.y 0..1),
        /// so the same mesh stretches to any aim distance, positions come from
        /// _VertPoints in the shader.
        /// </summary>
        public static void CreateParabolicMesh(int pairCount, float meshWidth, float range, float maxHeight,
            MeshFilter meshFilter)
        {
            int vertexCount = pairCount * 2;
            int quadCount = pairCount - 1;

            var vertices = new NativeArray<Vector3>(vertexCount, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            var uvs = new NativeArray<Vector2>(vertexCount, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            var settings = new NativeArray<Vector4>(vertexCount, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            var triangles = new NativeArray<int>(quadCount * 6, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);

            var meshJob = new ParabolicMeshJob
            {
                pairCount = pairCount,
                meshWidth = meshWidth,
                vertices = vertices,
                uvs = uvs,
                settings = settings
            };
            var triangleJob = new ParabolicTriangleJob { triangles = triangles };

            JobHandle meshHandle = meshJob.Schedule(pairCount, 64);
            JobHandle triangleHandle = triangleJob.Schedule(quadCount, 64);
            JobHandle.CombineDependencies(meshHandle, triangleHandle).Complete();

            Mesh mesh = new Mesh { name = "Parabolic Indicator" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetIndices(triangles, MeshTopology.Triangles, 0);
            mesh.SetUVs(1, settings);
            mesh.bounds = new Bounds(
                new Vector3(0.0f, maxHeight * 0.5f, range * 0.5f),
                new Vector3(meshWidth * 2.0f, maxHeight * 2.0f + range, range * 2.0f));

            vertices.Dispose();
            uvs.Dispose();
            settings.Dispose();
            triangles.Dispose();

            meshFilter.sharedMesh = mesh;
        }

        /// <summary>
        /// Solves a finite ballistic launch that starts at the origin, reaches the
        /// requested height, and lands at targetPos (x = horizontal distance,
        /// y = height difference). A safe fallback gravity is used when the global
        /// Y gravity is zero, inverted, NaN, or infinite.
        /// </summary>
        public static void CalculatePathWithHeight(
            Vector3 targetPos,
            float height,
            out float velocity,
            out float angle,
            out float time)
        {
            float horizontalDistance = Mathf.Abs(targetPos.x);
            float verticalDistance = IsFinite(targetPos.y) ? targetPos.y : 0.0f;
            float gravity = Mathf.Abs(Physics.gravity.y);
            if (IsFinite(gravity) == false || gravity < 0.0001f)
                gravity = 9.81f;

            float safeHeight = IsFinite(height) ? height : 1.0f;
            safeHeight = Mathf.Max(0.01f, safeHeight, verticalDistance + 0.01f);
            float verticalVelocity = Mathf.Sqrt(2.0f * gravity * safeHeight);
            float discriminant = Mathf.Max(
                0.0f,
                verticalVelocity * verticalVelocity -
                2.0f * gravity * verticalDistance);
            time = (verticalVelocity + Mathf.Sqrt(discriminant)) / gravity;
            if (IsFinite(time) == false || time < 0.0001f) time = 0.0001f;

            float horizontalVelocity = horizontalDistance / time;
            velocity = Mathf.Sqrt(
                horizontalVelocity * horizontalVelocity +
                verticalVelocity * verticalVelocity);
            angle = Mathf.Atan2(verticalVelocity, horizontalVelocity);
        }

        private static bool IsFinite(float value)
        {
            return float.IsNaN(value) == false && float.IsInfinity(value) == false;
        }

        #endregion Parabolic Mesh

        #region Curved Mesh

        /// <summary>
        /// Builds the fixed topology used by a curved indicator. The vertex shader
        /// replaces the zeroed vertex positions with the sampled left/right points
        /// supplied by <c>CurvedIndicator</c>, allowing range, ovalness, direction,
        /// and arc changes without changing the material or topology.
        /// </summary>
        public static void CreateCurvedMesh(
            int pairCount,
            float thickness,
            float range,
            float ovalness,
            bool is2D,
            MeshFilter meshFilter)
        {
            int vertexCount = pairCount * 2;
            int quadCount = pairCount - 1;

            var vertices = new Vector3[vertexCount];
            var uvs = new Vector2[vertexCount];
            var settings = new Vector4[vertexCount];
            var triangles = new int[quadCount * 6];

            for (int pairIndex = 0; pairIndex < pairCount; pairIndex++)
            {
                float pathFraction = (float)pairIndex / (pairCount - 1);
                int left = pairIndex * 2;
                int right = left + 1;

                // Positions are supplied at runtime through _VertPoints.
                vertices[left] = Vector3.zero;
                vertices[right] = Vector3.zero;
                uvs[left] = new Vector2(0.0f, pathFraction);
                uvs[right] = new Vector2(1.0f, pathFraction);
                settings[left] = new Vector4(1.0f, 0.0f, 1.0f, left);
                settings[right] = new Vector4(1.0f, 0.0f, 1.0f, right);
            }

            for (int quadIndex = 0; quadIndex < quadCount; quadIndex++)
            {
                int vertex = quadIndex * 2;
                int triangle = quadIndex * 6;

                triangles[triangle] = vertex;
                triangles[triangle + 1] = vertex + 2;
                triangles[triangle + 2] = vertex + 1;
                triangles[triangle + 3] = vertex + 1;
                triangles[triangle + 4] = vertex + 2;
                triangles[triangle + 5] = vertex + 3;
            }

            float depthRadius = range * ovalness;
            float lateralSize = range * 2.0f + thickness;
            float depthSize = depthRadius * 2.0f + thickness;
            float thicknessSize = Mathf.Max(0.1f, thickness);

            Mesh mesh = new Mesh
            {
                name = "Curved Indicator",
                vertices = vertices,
                uv = uvs,
                triangles = triangles,
                bounds = is2D
                    ? new Bounds(
                        new Vector3(0.0f, depthRadius, 0.0f),
                        new Vector3(lateralSize, depthSize, thicknessSize))
                    : new Bounds(
                        new Vector3(0.0f, 0.0f, depthRadius),
                        new Vector3(lateralSize, thicknessSize, depthSize))
            };
            mesh.SetUVs(1, settings);
            meshFilter.sharedMesh = mesh;
        }

        #endregion Curved Mesh

        private static Vector4[] GetMeshSettings(int amount, float uvYSize = 1.0f)
        {
            Vector4[] settings = new Vector4[amount];
            for (int i = 0; i < amount; i++)
            {
                settings[i] = new Vector4(0, 0, uvYSize, i);
            }

            return settings;
        }

        #region Target Mesh

        public static Mesh CreateTargetMesh(float radialSize, bool is2D)
        {
            Vector3[] vertices;
            if (is2D == true)
            {
                vertices = new Vector3[4]
                {
                    new Vector3(-0.5f, 0.0f, -0.5f) * radialSize,
                    new Vector3(0.5f, 0.0f, -0.5f) * radialSize,
                    new Vector3(-0.5f, 0.0f, 0.5f) * radialSize,
                    new Vector3(0.5f, 0.0f, 0.5f) * radialSize
                };
            }
            else
            {
                vertices = new Vector3[4]
                {
                    new Vector3(-0.5f, -0.5f, 0.0f) * radialSize,
                    new Vector3(0.5f, -0.5f, 0.0f) * radialSize,
                    new Vector3(-0.5f, 0.5f, 0.0f) * radialSize,
                    new Vector3(0.5f, 0.5f, 0.0f) * radialSize
                };
            }

            int[] tris = new int[6] { 0, 2, 1, 1, 2, 3 };

            Vector2[] uvs = new Vector2[4] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            Vector4[] settings = new Vector4[4]
            {
                new Vector4(0, 0, 0, 0),
                new Vector4(0, 0, 0, 1),
                new Vector4(0, 0, 0, 2),
                new Vector4(0, 0, 0, 3)
            };

            Mesh targetMesh = new Mesh
            {
                name = "Target Indicator",
                vertices = vertices,
                triangles = tris,
                uv = uvs
            };
            targetMesh.SetUVs(1, settings);
            targetMesh.bounds = new Bounds(Vector3.zero, Vector3.one * (radialSize * 2.0f));

            return targetMesh;
        }

        #endregion Target Mesh
    }
}

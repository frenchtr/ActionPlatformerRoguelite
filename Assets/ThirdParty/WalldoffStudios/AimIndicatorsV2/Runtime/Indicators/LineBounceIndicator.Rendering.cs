using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WalldoffStudios.AimIndicatorsV2
{
    public sealed partial class LineBounceIndicator
    {
        private void UpdateMesh()
        {
            if (ribbon == null)
            {
                ribbon = new PolylineRibbonMesh(MaximumPointCount + 1, "Line Bounce Indicator");
            }

            UpdateRibbon();

            if (meshFilter.sharedMesh != ribbon.Mesh)
            {
                meshFilter.sharedMesh = ribbon.Mesh;
                TrackGeneratedMesh();
            }

            SetRenderFloat(IndicatorShape, 1.0f);
            SetRenderFloat(UseMeshVertices, 1.0f);
        }

        // Same proportions as the straight line mesh: the last MeshWidth units of the
        // path show the top quarter of the texture (the tip) without stretching.
        private const float TipUvStart = 0.75f;
        private readonly Vector3[] ribbonPoints = new Vector3[MaximumPointCount + 1];

        private void UpdateRibbon()
        {
            int count = solvedPointCount;
            float total = 0.0f;
            for (int i = 1; i < count; i++)
                total += Vector3.Distance(solvedLocalPoints[i - 1], solvedLocalPoints[i]);

            // Keep the tip on the final segment so it never folds around a bounce.
            float lastSegment = count >= 2
                ? Vector3.Distance(solvedLocalPoints[count - 2], solvedLocalPoints[count - 1])
                : total;
            float tipLength = Mathf.Min(settings.MeshWidth, Mathf.Min(total * 0.5f, lastSegment * 0.95f));
            float bodyLength = total - tipLength;

            // Insert a vertex row where the tip starts so the UV split is exact.
            int written = 0;
            float travelled = 0.0f;
            bool inserted = tipLength <= 0.0001f;
            for (int i = 0; i < count; i++)
            {
                if (i > 0 && inserted == false)
                {
                    float segment = Vector3.Distance(solvedLocalPoints[i - 1], solvedLocalPoints[i]);
                    if (travelled + segment > bodyLength + 0.0001f && bodyLength - travelled > 0.0001f)
                    {
                        float f = (bodyLength - travelled) / segment;
                        ribbonPoints[written++] = Vector3.Lerp(solvedLocalPoints[i - 1], solvedLocalPoints[i], f);
                        inserted = true;
                    }
                    travelled += segment;
                }
                ribbonPoints[written++] = solvedLocalPoints[i];
            }

            ribbon.Update(
                ribbonPoints,
                written,
                settings.MeshWidth,
                Is2D ? Vector3.forward : Vector3.up,
                tipLength,
                TipUvStart);
        }

        private void ReleaseMeshBackend()
        {
            meshFilter.sharedMesh = null;
            TrackGeneratedMesh();
            ribbon = null;
        }

        private void UpdateSegmentProjectors()
        {
            int segmentCount = Mathf.Min(solvedPointCount - 1, MaximumSegmentCount);
            if (segmentCount <= 0)
            {
                throw new System.InvalidOperationException(
                    "A line-bounce path must contain at least one solved segment.");
            }

            segmentProjectors[0] = DecalProjector;
            float totalLength = Mathf.Max(solvedLength, MinimumSegmentLength);
            float cumulativeLength = 0.0f;
            Vector3 preferredNormal = transform.up;

            for (int segmentIndex = 0; segmentIndex < segmentCount; segmentIndex++)
            {
                DecalProjector projector = GetOrCreateSegmentProjector(segmentIndex);
                Vector3 start = solvedWorldPoints[segmentIndex];
                Vector3 end = solvedWorldPoints[segmentIndex + 1];
                Vector3 segment = end - start;
                float segmentLength = Mathf.Max(segment.magnitude, MinimumSegmentLength);
                Vector3 direction = segment / segmentLength;

                Vector3 lateral = Vector3.Cross(preferredNormal, direction);
                if (lateral.sqrMagnitude <= MinimumSegmentLength * MinimumSegmentLength)
                    lateral = transform.right;
                lateral.Normalize();
                Vector3 projectionNormal = Vector3.Cross(direction, lateral).normalized;

                Transform projectorTransform = projector.transform;
                projectorTransform.position = start;
                projectorTransform.rotation =
                    Quaternion.LookRotation(-projectionNormal, direction);
                projectorTransform.localScale = Vector3.one;

                projector.material = OwnedDecalMaterial;
                ApplyDecalProjectorSettings(projector);
                ConfigureDecalProjector(
                    projector,
                    settings.MeshWidth,
                    segmentLength,
                    new Vector2(0.0f, segmentLength * 0.5f));
                projector.uvScale = new Vector2(1.0f, segmentLength / totalLength);
                projector.uvBias = new Vector2(0.0f, cumulativeLength / totalLength);
                cumulativeLength += segmentLength;
            }

            SegmentDecalProjectorUtility.DeactivateFrom(
                segmentProjectors,
                segmentCount);
            SetSegmentProjectorVisibility(AimVisibilityRequested);
        }

        private DecalProjector GetOrCreateSegmentProjector(int segmentIndex)
        {
            DecalProjector projector = segmentProjectors[segmentIndex];
            if (ReferenceEquals(projector, null) == false)
                return projector;

            projector = CreateAdditionalDecalProjector(
                $"Aim Indicator Bounce Segment {segmentIndex + 1}");
            segmentProjectors[segmentIndex] = projector;
            return projector;
        }

        private void SetSegmentProjectorVisibility(bool visible)
        {
            if (UsesDecal == false) return;
            int segmentCount = Mathf.Min(
                solvedPointCount - 1,
                MaximumSegmentCount);
            SegmentDecalProjectorUtility.SetVisibility(
                segmentProjectors,
                segmentCount,
                ShouldDisplayIndicator(visible));
        }

        private void DisableAdditionalProjectors()
        {
            SegmentDecalProjectorUtility.DeactivateFrom(segmentProjectors, 1);
        }

        private void ResizeRaycastBuffers()
        {
            int raycastCount = settings.Raycasts;
            if (Is2D || UsesSurfaceFollowing)
            {
                DisposeRaycastBuffers();
                return;
            }
            if (raycastCommands.IsCreated && raycastCommands.Length == raycastCount) return;

            DisposeRaycastBuffers();
            Allocator allocator = Application.isPlaying
                ? Allocator.Persistent
                : Allocator.TempJob;
            raycastCommands = new NativeArray<RaycastCommand>(
                raycastCount,
                allocator,
                NativeArrayOptions.UninitializedMemory);
            raycastResults = new NativeArray<RaycastHit>(
                raycastCount,
                allocator,
                NativeArrayOptions.UninitializedMemory);
        }

        private void DisposeRaycastBuffers()
        {
            if (raycastCommands.IsCreated) raycastCommands.Dispose();
            if (raycastResults.IsCreated) raycastResults.Dispose();
        }
    }
}

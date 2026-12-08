using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Smoothly adjusts this object's local Y scale while the configured keys are held.
    /// Direct child cube obstacles stay anchored to the same terrain points without
    /// inheriting the terrain's full vertical stretch.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public sealed class GroundScaleLerp : MonoBehaviour
    {
        private const uint DefaultDecalReceiverMask = 1u << 1;
        private const float ScaleEpsilon = 0.00001f;

        [Header("Controls")]
        [SerializeField] private KeyCode decreaseKey = KeyCode.C;
        [SerializeField] private KeyCode increaseKey = KeyCode.V;

        [Header("Y Scale")]
        [SerializeField, Min(0.0f)] private float minimumYScale = 0.05f;
        [SerializeField, Min(0.0f)] private float maximumYScale = 5.0f;
        [SerializeField, Min(0.0f)] private float scaleUnitsPerSecond = 1.0f;
        [SerializeField, Min(0.01f)] private float lerpSpeed = 10.0f;

        [Header("Child Obstacle Grounding")]
        [SerializeField] private bool scaleChildObstacles = true;
        [SerializeField] private MeshCollider groundCollider;
        [SerializeField, Min(0.0f)] private float obstacleGroundEmbed = 0.02f;
        [SerializeField, Min(0.01f)] private float minimumObstacleWorldHeight = 1.25f;
        [SerializeField, Min(0.01f)] private float maximumObstacleWorldHeight = 7.0f;
        [SerializeField, Range(0.0f, 1.0f)] private float obstacleHeightResponse = 0.25f;

        [Header("Demo Decal Receivers")]
        [SerializeField] private bool filterChildObstaclesFromDecals = true;
        [SerializeField] private RenderingLayerMask decalReceiverRenderingLayer =
            (RenderingLayerMask)DefaultDecalReceiverMask;

        private readonly List<ObstacleState> obstacleStates = new List<ObstacleState>();
        private float targetYScale;
        private float obstacleReferenceYScale;

        private sealed class ObstacleState
        {
            public Transform Transform;
            public Bounds MeshBounds;
            public float MeshHeight;
            public float MeshBottom;
            public float GroundLocalBottom;
            public float AuthoredWorldHeight;
            public bool HasTerrainAnchor;
            public Vector3 CenterTerrainAnchorLocal;
            public Vector3[] FootprintTerrainAnchorsLocal;
        }

        private void OnEnable()
        {
            targetYScale = Mathf.Clamp(
                transform.localScale.y,
                minimumYScale,
                maximumYScale);
            RefreshChildObstacles();
            bool changed = UpdateChildObstacleHeights(transform.localScale.y);
            if (changed) Physics.SyncTransforms();
        }

        private void Update()
        {
            float input = 0.0f;
            if (DemoKeyboard.GetKey(decreaseKey)) input -= 1.0f;
            if (DemoKeyboard.GetKey(increaseKey)) input += 1.0f;

            if (input != 0.0f)
            {
                targetYScale = Mathf.Clamp(
                    targetYScale + input * scaleUnitsPerSecond * Time.deltaTime,
                    minimumYScale,
                    maximumYScale);
            }

            Vector3 scale = transform.localScale;
            float blend = 1.0f - Mathf.Exp(-Mathf.Max(0.01f, lerpSpeed) * Time.deltaTime);
            float nextYScale = Mathf.Lerp(scale.y, targetYScale, blend);
            if (Mathf.Abs(nextYScale - targetYScale) <= ScaleEpsilon)
                nextYScale = targetYScale;

            bool groundScaleChanged = Mathf.Abs(nextYScale - scale.y) > ScaleEpsilon;
            if (groundScaleChanged)
            {
                scale.y = nextYScale;
                transform.localScale = scale;
            }

            bool obstaclesChanged = UpdateChildObstacleHeights(
                transform.localScale.y);
            if (groundScaleChanged || obstaclesChanged)
            {
                // Physics queries otherwise see the previous FixedUpdate transforms,
                // which makes collision-clipped decals trail behind the moving terrain.
                Physics.SyncTransforms();
            }
        }

        /// <summary>
        /// Changes the requested vertical scale. Immediate mode is useful for scripted
        /// terrain changes and applies obstacle grounding in the same call.
        /// </summary>
        public void SetTargetYScale(float yScale, bool immediate = false)
        {
            targetYScale = Mathf.Clamp(yScale, minimumYScale, maximumYScale);
            if (!immediate) return;

            Vector3 scale = transform.localScale;
            scale.y = targetYScale;
            transform.localScale = scale;
            UpdateChildObstacleHeights(targetYScale);
            Physics.SyncTransforms();
        }

        /// <summary>
        /// Rebuilds the cache of direct child cubes managed by this component. Their
        /// exact contact points on the terrain collider are retained in terrain-local
        /// space, so vertical exaggeration cannot leave them floating.
        /// </summary>
        public void RefreshChildObstacles()
        {
            obstacleStates.Clear();
            obstacleReferenceYScale = Mathf.Max(
                Mathf.Abs(transform.localScale.y),
                0.0001f);

            ResolveGroundCollider();
            Physics.SyncTransforms();

            if (scaleChildObstacles)
            {
                foreach (Transform child in transform)
                {
                    if (!child.TryGetComponent(out BoxCollider _) ||
                        !child.TryGetComponent(out MeshFilter meshFilter) ||
                        meshFilter.sharedMesh == null)
                    {
                        continue;
                    }

                    Bounds meshBounds = meshFilter.sharedMesh.bounds;
                    float meshHeight = Mathf.Max(meshBounds.size.y, 0.0001f);
                    GetWorldYExtents(child, meshBounds, out float worldBottom, out float worldTop);

                    var state = new ObstacleState
                    {
                        Transform = child,
                        MeshBounds = meshBounds,
                        MeshHeight = meshHeight,
                        MeshBottom = meshBounds.center.y - meshBounds.extents.y,
                        GroundLocalBottom = transform.InverseTransformPoint(
                            new Vector3(child.position.x, worldBottom, child.position.z)).y,
                        AuthoredWorldHeight = Mathf.Max(worldTop - worldBottom, 0.0001f),
                    };

                    state.HasTerrainAnchor = TryCaptureTerrainAnchor(
                        child.position,
                        out state.CenterTerrainAnchorLocal);
                    if (state.HasTerrainAnchor)
                    {
                        float centerGround = groundCollider.transform.TransformPoint(
                            state.CenterTerrainAnchorLocal).y;
                        // The managed foundation may already extend below the
                        // terrain after a previous refresh. Capture only the height
                        // visible above the center contact so refreshing is idempotent.
                        state.AuthoredWorldHeight = Mathf.Max(
                            worldTop - centerGround,
                            0.0001f);
                    }
                    state.FootprintTerrainAnchorsLocal = state.HasTerrainAnchor
                        ? CaptureFootprintTerrainAnchors(child, meshBounds)
                        : null;
                    obstacleStates.Add(state);
                }
            }

            ConfigureDecalReceiverLayers();
        }

        /// <summary>
        /// Uses a dedicated URP rendering-layer bit for the terrain and every decal
        /// projector while removing that bit from child obstacles. Default lighting
        /// bits remain untouched, so obstacles stay lit but cannot receive decals.
        /// </summary>
        public void ConfigureDecalReceiverLayers()
        {
            if (!filterChildObstaclesFromDecals) return;

            uint receiverMask = decalReceiverRenderingLayer.value;
            if (receiverMask == 0u) receiverMask = DefaultDecalReceiverMask;
            uint defaultMask = RenderingLayerMask.defaultRenderingLayerMask.value;

            Renderer[] terrainRenderers = GetComponentsInChildren<Renderer>(true);
            for (int rendererIndex = 0; rendererIndex < terrainRenderers.Length; rendererIndex++)
            {
                Renderer renderer = terrainRenderers[rendererIndex];
                uint currentMask = renderer.renderingLayerMask;
                if (currentMask == 0u) currentMask = defaultMask;
                renderer.renderingLayerMask = currentMask | receiverMask;
            }

            for (int stateIndex = 0; stateIndex < obstacleStates.Count; stateIndex++)
            {
                ObstacleState state = obstacleStates[stateIndex];
                if (state.Transform == null) continue;

                Renderer[] obstacleRenderers =
                    state.Transform.GetComponentsInChildren<Renderer>(true);
                for (int rendererIndex = 0;
                     rendererIndex < obstacleRenderers.Length;
                     rendererIndex++)
                {
                    Renderer renderer = obstacleRenderers[rendererIndex];
                    uint obstacleMask = renderer.renderingLayerMask & ~receiverMask;
                    renderer.renderingLayerMask = obstacleMask != 0u
                        ? obstacleMask
                        : defaultMask;
                }
            }

            Scene scene = gameObject.scene;
            if (!scene.IsValid()) return;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int rootIndex = 0; rootIndex < roots.Length; rootIndex++)
            {
                IndicatorSettings[] indicatorSettings =
                    roots[rootIndex].GetComponentsInChildren<IndicatorSettings>(true);
                for (int settingsIndex = 0;
                     settingsIndex < indicatorSettings.Length;
                     settingsIndex++)
                {
                    IndicatorSettings current = indicatorSettings[settingsIndex];
                    bool settingsChanged =
                        current.DecalRenderingLayerMask.value != receiverMask;
                    if (settingsChanged)
                        current.DecalRenderingLayerMask = receiverMask;

                    if (Application.isPlaying &&
                        current.TryGetComponent(out IndicatorBase indicator) &&
                        indicator.IsInitialized)
                    {
                        bool projectorIsStale = indicator.DecalProjector != null &&
                            indicator.DecalProjector.renderingLayerMask.value != receiverMask;
                        if (settingsChanged || projectorIsStale)
                            indicator.OnValuesUpdated();
                    }
                }
            }
        }

        private bool UpdateChildObstacleHeights(float currentGroundYScale)
        {
            if (!scaleChildObstacles || obstacleStates.Count == 0)
                return false;

            float scaleRatio = Mathf.Max(Mathf.Abs(currentGroundYScale), 0.0001f) /
                               obstacleReferenceYScale;
            float heightMultiplier = Mathf.Pow(scaleRatio, obstacleHeightResponse);
            float inheritedYScale = Mathf.Max(Mathf.Abs(transform.lossyScale.y), 0.0001f);
            bool changed = false;

            for (int i = obstacleStates.Count - 1; i >= 0; i--)
            {
                ObstacleState state = obstacleStates[i];
                if (state.Transform == null)
                {
                    obstacleStates.RemoveAt(i);
                    changed = true;
                    continue;
                }

                float aboveGroundWorldHeight = Mathf.Clamp(
                    state.AuthoredWorldHeight * heightMultiplier,
                    minimumObstacleWorldHeight,
                    maximumObstacleWorldHeight);
                float desiredBottom = 0.0f;
                float foundationDepth = 0.0f;
                if (state.HasTerrainAnchor && groundCollider != null)
                {
                    float centerGround = groundCollider.transform.TransformPoint(
                        state.CenterTerrainAnchorLocal).y;
                    float lowestGround = centerGround;
                    Vector3[] footprintAnchors = state.FootprintTerrainAnchorsLocal;
                    if (footprintAnchors != null)
                    {
                        for (int anchorIndex = 0;
                             anchorIndex < footprintAnchors.Length;
                             anchorIndex++)
                        {
                            float footprintY = groundCollider.transform.TransformPoint(
                                footprintAnchors[anchorIndex]).y;
                            lowestGround = Mathf.Min(lowestGround, footprintY);
                        }
                    }

                    // Keep the authored amount visible above the center contact,
                    // but extend the hidden foundation down to the lowest sampled
                    // terrain point. Broad horizontal walls therefore cannot hover
                    // over an increasingly steep raised slope.
                    foundationDepth = Mathf.Max(0.0f, centerGround - lowestGround) +
                                      obstacleGroundEmbed;
                    desiredBottom = lowestGround - obstacleGroundEmbed;
                }

                float totalWorldHeight = aboveGroundWorldHeight + foundationDepth;
                Vector3 localScale = state.Transform.localScale;
                float scaleSign = localScale.y < 0.0f ? -1.0f : 1.0f;
                float nextLocalYScale = scaleSign * totalWorldHeight /
                                        (inheritedYScale * state.MeshHeight);
                if (Mathf.Abs(localScale.y - nextLocalYScale) > ScaleEpsilon)
                {
                    localScale.y = nextLocalYScale;
                    state.Transform.localScale = localScale;
                    changed = true;
                }

                if (state.HasTerrainAnchor && groundCollider != null)
                {
                    GetWorldYExtents(
                        state.Transform,
                        state.MeshBounds,
                        out float currentBottom,
                        out _);
                    float verticalCorrection = desiredBottom - currentBottom;
                    if (Mathf.Abs(verticalCorrection) > ScaleEpsilon)
                    {
                        Vector3 worldPosition = state.Transform.position;
                        worldPosition.y += verticalCorrection;
                        state.Transform.position = worldPosition;
                        changed = true;
                    }
                }
                else
                {
                    // Fallback for terrain without a raycastable MeshCollider.
                    Vector3 localPosition = state.Transform.localPosition;
                    float nextLocalY = state.GroundLocalBottom -
                                       state.MeshBottom * localScale.y;
                    if (Mathf.Abs(localPosition.y - nextLocalY) > ScaleEpsilon)
                    {
                        localPosition.y = nextLocalY;
                        state.Transform.localPosition = localPosition;
                        changed = true;
                    }
                }
            }

            return changed;
        }

        private void ResolveGroundCollider()
        {
            if (groundCollider != null &&
                (groundCollider.transform == transform ||
                 groundCollider.transform.IsChildOf(transform)))
            {
                return;
            }

            groundCollider = null;
            MeshCollider[] candidates = GetComponentsInChildren<MeshCollider>(true);
            for (int candidateIndex = 0; candidateIndex < candidates.Length; candidateIndex++)
            {
                MeshCollider candidate = candidates[candidateIndex];
                if (candidate.sharedMesh == null || !candidate.enabled) continue;
                groundCollider = candidate;
                return;
            }
        }

        private Vector3[] CaptureFootprintTerrainAnchors(
            Transform obstacle,
            Bounds meshBounds)
        {
            var anchors = new List<Vector3>(9);
            float bottom = meshBounds.center.y - meshBounds.extents.y;
            for (int xIndex = -1; xIndex <= 1; xIndex++)
            {
                for (int zIndex = -1; zIndex <= 1; zIndex++)
                {
                    Vector3 localProbe = new Vector3(
                        meshBounds.center.x + meshBounds.extents.x * xIndex,
                        bottom,
                        meshBounds.center.z + meshBounds.extents.z * zIndex);
                    if (TryCaptureTerrainAnchor(
                            obstacle.TransformPoint(localProbe),
                            out Vector3 anchor))
                    {
                        anchors.Add(anchor);
                    }
                }
            }

            return anchors.ToArray();
        }

        private bool TryCaptureTerrainAnchor(
            Vector3 worldProbePoint,
            out Vector3 terrainAnchorLocal)
        {
            terrainAnchorLocal = Vector3.zero;
            if (groundCollider == null || !groundCollider.enabled ||
                !groundCollider.gameObject.activeInHierarchy)
            {
                return false;
            }

            Bounds terrainBounds = groundCollider.bounds;
            float margin = Mathf.Max(1.0f, terrainBounds.size.y + 1.0f);
            float probeY = Mathf.Max(terrainBounds.max.y, worldProbePoint.y) + margin;
            float probeDistance = probeY - terrainBounds.min.y + margin;
            var ray = new Ray(
                new Vector3(worldProbePoint.x, probeY, worldProbePoint.z),
                Vector3.down);
            if (!groundCollider.Raycast(ray, out RaycastHit hit, probeDistance))
                return false;

            terrainAnchorLocal = groundCollider.transform.InverseTransformPoint(hit.point);
            return true;
        }

        private static void GetWorldYExtents(
            Transform target,
            Bounds localBounds,
            out float minimumY,
            out float maximumY)
        {
            minimumY = float.PositiveInfinity;
            maximumY = float.NegativeInfinity;
            Vector3 center = localBounds.center;
            Vector3 extents = localBounds.extents;

            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 corner = center + Vector3.Scale(
                            extents,
                            new Vector3(x, y, z));
                        float worldY = target.TransformPoint(corner).y;
                        minimumY = Mathf.Min(minimumY, worldY);
                        maximumY = Mathf.Max(maximumY, worldY);
                    }
                }
            }
        }

        private void OnValidate()
        {
            minimumYScale = Mathf.Max(0.0f, minimumYScale);
            maximumYScale = Mathf.Max(minimumYScale, maximumYScale);
            scaleUnitsPerSecond = Mathf.Max(0.0f, scaleUnitsPerSecond);
            lerpSpeed = Mathf.Max(0.01f, lerpSpeed);

            obstacleGroundEmbed = Mathf.Max(0.0f, obstacleGroundEmbed);
            minimumObstacleWorldHeight = Mathf.Max(0.01f, minimumObstacleWorldHeight);
            maximumObstacleWorldHeight = Mathf.Max(
                minimumObstacleWorldHeight,
                maximumObstacleWorldHeight);
            obstacleHeightResponse = Mathf.Clamp01(obstacleHeightResponse);
            if (decalReceiverRenderingLayer.value == 0u)
                decalReceiverRenderingLayer = DefaultDecalReceiverMask;
        }
    }
}

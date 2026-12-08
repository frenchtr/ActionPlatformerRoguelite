using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Renders a ballistic-shaped ribbon in indicator-local space. Every sampled
    /// center point, including the endpoint, is transformed exactly once by the
    /// indicator hierarchy. In 3D the path occupies local XYZ (local Y is height);
    /// in 2D it occupies local XY and local Z is always zero.
    /// </summary>
    public partial class ParabolicIndicator : IndicatorBase, IAimDirectionIndicator
    {
        private const float MinimumDistance = 0.0001f;
        private const float GroundHeightTolerance = 0.05f;
        private const int ShaderVertexCapacity = 800;
        private const int MaximumParameterSearchIterations = 32;

        private sealed class ApplyOptionsState
        {
            public Vector3[] PathCenters;
            public Vector4[] VertPoints;
            public Vector4[] ShaderVertPoints;
            public int PairCount;
            public bool HasResolvedEndPoint;
            public bool GroundHitDetected;
            public RaycastHit LastGroundHit;
            public Vector3 ResolvedEndPointLocal;
            public Vector3 ResolvedPathEndPointLocal;
            public Vector3 ResolvedTangentLocal;
            public Vector3 TrajectoryPlanarEndLocal;
            public Vector3 TrajectoryArcAxisLocal;
            public float TrajectoryAxisEnd;
            public float TrajectoryArcCoefficient;
            public float ResolvedPathParameter;
            public float CurrentAimMagnitude;
            public float ConfiguredRange;
            public bool ConfiguredIs2D;
            public bool TargetConfigurationTracked;
            public float Stored3DTargetHeight;
            public bool HasStored3DTargetHeight;
            public bool ReserveShaderVertexCapacity;
        }

        private Vector3[] pathCenters = System.Array.Empty<Vector3>();
        private Vector4[] vertPoints = System.Array.Empty<Vector4>();
        private readonly Vector4[] shaderVertPoints =
            new Vector4[ShaderVertexCapacity];
        private int pairCount;
        private bool hasResolvedEndPoint;
        private bool groundHitDetected;
        private RaycastHit lastGroundHit;
        private Vector3 resolvedEndPointLocal;
        private Vector3 resolvedPathEndPointLocal;
        private Vector3 resolvedTangentLocal;
        private Vector3 trajectoryPlanarEndLocal;
        private Vector3 trajectoryArcAxisLocal;
        private float trajectoryAxisEnd;
        private float trajectoryArcCoefficient;
        private float resolvedPathParameter = 1.0f;
        private float currentAimMagnitude = 1.0f;
        private float configuredRange;
        private bool configuredIs2D;
        private bool targetConfigurationTracked;
        private float stored3DTargetHeight;
        private bool hasStored3DTargetHeight;
        private bool reserveShaderVertexCapacity;

        private static readonly int VertPoints = Shader.PropertyToID("_VertPoints");
        private static readonly int PathScale = Shader.PropertyToID("_PathScale");
        private static readonly int IndicatorShape = Shader.PropertyToID("_IndicatorType");

        /// <summary>
        /// True when the current extended trajectory found a collider in
        /// <see cref="IndicatorSettings.GroundMask"/>. False means it ended at its
        /// configured empty-air safety cap (or ground extension is disabled).
        /// </summary>
        public bool GroundHitDetected
        {
            get
            {
                return groundHitDetected;
            }
        }

        /// <summary>Current world-space endpoint distance from the trajectory origin.</summary>
        public float ResolvedDistance
        {
            get
            {
                return Vector3.Distance(transform.position, EndPointWorld);
            }
        }

        public override Vector3 EndPointWorld
        {
            get
            {
                Transform endPointTarget = settings.EndPointTarget;
                return hasResolvedEndPoint
                    ? transform.TransformPoint(resolvedEndPointLocal)
                    : endPointTarget.position;
            }
        }

        /// <summary>
        /// Supplies the final rendered tangent so an end-attached child agrees with
        /// the trajectory even beneath rotated or non-uniformly scaled parents.
        /// </summary>
        public override Quaternion EndPointRotationWorld
        {
            get
            {
                Vector3 worldDirection = transform.TransformVector(
                    resolvedTangentLocal);
                if (worldDirection.sqrMagnitude <= MinimumDistance * MinimumDistance)
                    return transform.rotation;

                worldDirection.Normalize();
                if (Is2D)
                    return Quaternion.LookRotation(transform.forward, worldDirection);

                Vector3 up = transform.up;
                if (Mathf.Abs(Vector3.Dot(up, worldDirection)) > 0.999f)
                    up = transform.right;
                return Quaternion.LookRotation(worldDirection, up);
            }
        }

        /// <summary>Returns the latest physical ground hit, when one exists.</summary>
        public bool TryGetGroundHit(out RaycastHit hit)
        {
            hit = lastGroundHit;
            return groundHitDetected;
        }

        protected override void SetIndicatorType() =>
            IndicatorType = IndicatorType.PARABOLIC;

        protected override void OnInitialize()
        {
            if (settings.EndPointTarget == null)
                settings.CreateDefaultEndPointTarget();
            if (settings.EndPointTarget == null)
            {
                throw new System.InvalidOperationException(
                    "Parabolic indicator setup did not create its endpoint target.");
            }
            NormalizeDefaultTargetFor2D();
            TrackTargetConfiguration();

            SetRenderFloat(IndicatorShape, 4.0f);
            CreateGeometry();
            ToggleAimRenderer(false);
        }

        private void OnEnable()
        {
            if (IsInitialized) RecomputePath();
        }

        protected override object CaptureDerivedApplyOptionsState()
        {
            return new ApplyOptionsState
            {
                PathCenters = (Vector3[])pathCenters.Clone(),
                VertPoints = (Vector4[])vertPoints.Clone(),
                ShaderVertPoints = (Vector4[])shaderVertPoints.Clone(),
                PairCount = pairCount,
                HasResolvedEndPoint = hasResolvedEndPoint,
                GroundHitDetected = groundHitDetected,
                LastGroundHit = lastGroundHit,
                ResolvedEndPointLocal = resolvedEndPointLocal,
                ResolvedPathEndPointLocal = resolvedPathEndPointLocal,
                ResolvedTangentLocal = resolvedTangentLocal,
                TrajectoryPlanarEndLocal = trajectoryPlanarEndLocal,
                TrajectoryArcAxisLocal = trajectoryArcAxisLocal,
                TrajectoryAxisEnd = trajectoryAxisEnd,
                TrajectoryArcCoefficient = trajectoryArcCoefficient,
                ResolvedPathParameter = resolvedPathParameter,
                CurrentAimMagnitude = currentAimMagnitude,
                ConfiguredRange = configuredRange,
                ConfiguredIs2D = configuredIs2D,
                TargetConfigurationTracked = targetConfigurationTracked,
                Stored3DTargetHeight = stored3DTargetHeight,
                HasStored3DTargetHeight = hasStored3DTargetHeight,
                ReserveShaderVertexCapacity = reserveShaderVertexCapacity,
            };
        }

        protected override void RestoreDerivedApplyOptionsState(object state)
        {
            if (!(state is ApplyOptionsState snapshot)) return;

            pathCenters = snapshot.PathCenters;
            vertPoints = snapshot.VertPoints;
            System.Array.Copy(
                snapshot.ShaderVertPoints,
                shaderVertPoints,
                Mathf.Min(snapshot.ShaderVertPoints.Length,
                    shaderVertPoints.Length));
            pairCount = snapshot.PairCount;
            hasResolvedEndPoint = snapshot.HasResolvedEndPoint;
            groundHitDetected = snapshot.GroundHitDetected;
            lastGroundHit = snapshot.LastGroundHit;
            resolvedEndPointLocal = snapshot.ResolvedEndPointLocal;
            resolvedPathEndPointLocal = snapshot.ResolvedPathEndPointLocal;
            resolvedTangentLocal = snapshot.ResolvedTangentLocal;
            trajectoryPlanarEndLocal = snapshot.TrajectoryPlanarEndLocal;
            trajectoryArcAxisLocal = snapshot.TrajectoryArcAxisLocal;
            trajectoryAxisEnd = snapshot.TrajectoryAxisEnd;
            trajectoryArcCoefficient = snapshot.TrajectoryArcCoefficient;
            resolvedPathParameter = snapshot.ResolvedPathParameter;
            currentAimMagnitude = snapshot.CurrentAimMagnitude;
            configuredRange = snapshot.ConfiguredRange;
            configuredIs2D = snapshot.ConfiguredIs2D;
            targetConfigurationTracked = snapshot.TargetConfigurationTracked;
            stored3DTargetHeight = snapshot.Stored3DTargetHeight;
            hasStored3DTargetHeight = snapshot.HasStored3DTargetHeight;
            reserveShaderVertexCapacity = snapshot.ReserveShaderVertexCapacity;
        }

        public override void OnValuesUpdated()
        {
            base.OnValuesUpdated();
            UpdateTargetForConfigurationChange();
            SetRenderFloat(IndicatorShape, 4.0f);
            CreateGeometry();
        }

        private void CreateGeometry()
        {
            pairCount = settings.ParabolicPoints;

            if (UsesDecal)
            {
                meshFilter.sharedMesh = null;
                TrackGeneratedMesh();

                vertPoints = System.Array.Empty<Vector4>();
                pathCenters = System.Array.Empty<Vector3>();
                reserveShaderVertexCapacity = false;
                RecomputePath();
                return;
            }

            float geometryRange = settings.ExtendToGround && Is2D == false
                ? settings.MaxTotalRange
                : settings.Range;
            MeshGenerator.CreateParabolicMesh(
                pairCount,
                settings.MeshWidth,
                geometryRange,
                settings.AdaptiveHeight ? settings.MaxHeight : settings.Height,
                meshFilter);
            TrackGeneratedMesh();

            vertPoints = new Vector4[pairCount * 2];
            pathCenters = new Vector3[pairCount];
            reserveShaderVertexCapacity = true;
            RecomputePath();
        }

        public override void ToggleAim(bool toggle)
        {
            ToggleAimRenderer(toggle);
        }

        public override void UpdateAim(Vector2 aimDir)
        {
            float aimMagnitude = aimDir.magnitude;
            if (aimMagnitude < 0.1f) return;

            currentAimMagnitude = Mathf.Clamp(aimMagnitude, 0.1f, 1.0f);
            UpdateTargetPos(currentAimMagnitude);
            RecomputePath();
        }

        /// <summary>
        /// Immediately rechecks terrain and redraws the current trajectory without
        /// changing its aim amount. Call this after moving the endpoint or ground.
        /// </summary>
        public void RefreshPath()
        {
            RecomputePath();
        }

    }
}

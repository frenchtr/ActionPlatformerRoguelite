using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Optional overrides used when an indicator is created or reconfigured.
    /// Leave any property unset and the value from <see cref="IndicatorSettings"/>
    /// is kept. Nullable value types make values such as false and zero explicit
    /// overrides rather than accidental replacements for the package defaults.
    /// </summary>
    public struct IndicatorOptions
    {
        // GameObject / renderer setup.
        public string Name { get; set; }
        public Material Material { get; set; }
        public Vector3? LocalPosition { get; set; }
        public Quaternion? LocalRotation { get; set; }
        public Vector3? LocalScale { get; set; }
        public bool? Is2D { get; set; }

        // URP decal backend. Supported by every built-in indicator type in 3D.
        // One bool is enough to opt in; the remaining values are optional tuning.
        public bool? UseDecal { get; set; }
        /// <summary>
        /// URP rendering layers that may receive this projector. Give walkable
        /// surfaces a matching rendering-layer bit and leave it off obstacles to
        /// prevent decals from appearing on obstacle tops.
        /// </summary>
        public uint? DecalRenderingLayerMask { get; set; }
        public float? DecalProjectionDepth { get; set; }
        public float? DecalDrawDistance { get; set; }
        public float? DecalFadeStart { get; set; }
        public float? DecalAngleFadeStart { get; set; }
        public float? DecalAngleFadeEnd { get; set; }

        // Shared indicator settings.
        public bool? AlwaysDisplayIndicator { get; set; }
        public Transform EndPointTarget { get; set; }
        public Texture2D MainTexture { get; set; }
        public float? Range { get; set; }
        public float? Offset { get; set; }
        public float? Brightness { get; set; }
        public Color? MainColor { get; set; }
        public bool? UseFillEffect { get; set; }
        public Color? FillColor { get; set; }
        public float? FillSpeed { get; set; }

        // Shared collision settings (Raycasts is specific to cone/line bundles).
        public int? Raycasts { get; set; }
        public float? TimeBetweenRaycasts { get; set; }
        public LayerMask? ObstacleMask { get; set; }
        public bool? UseHitDetection { get; set; }
        public bool? FollowSurface { get; set; }
        public LayerMask? SurfaceMask { get; set; }
        public float? SurfaceProbeDistance { get; set; }
        public float? SurfaceSampleDistance { get; set; }
        public float? SurfaceRayOffset { get; set; }
        public bool? DrawDebug { get; set; }
        public float? MinDistanceForUpdate { get; set; }
        public float? LerpTime { get; set; }

        // Cone settings.
        public float? FOV { get; set; }
        public float? FovLerpSpeed { get; set; }
        public float? HitLerpSpeed { get; set; }
        public float? Distortion { get; set; }

        // Line and line-bounce settings.
        public float? MeshWidth { get; set; }
        public float? EdgePadding { get; set; }
        public int? MaxBounces { get; set; }

        // Parabolic settings.
        public float? Height { get; set; }
        public bool? AdaptiveHeight { get; set; }
        public float? HeightPerDistance { get; set; }
        public float? MinHeight { get; set; }
        public float? MaxHeight { get; set; }
        public int? ParabolicPoints { get; set; }
        public float? TextureTiling { get; set; }
        public bool? ExtendToGround { get; set; }
        public LayerMask? GroundMask { get; set; }
        public float? GroundProbeDistance { get; set; }
        public float? MaxTotalRange { get; set; }
        public int? GroundCheckResolution { get; set; }

        // Curved settings. ArcDegrees = 360 creates a complete ring.
        public float? ArcDegrees { get; set; }
        public CurvedIndicatorDirection? CurveDirection { get; set; }
        public float? Ovalness { get; set; }
        public float? Thickness { get; set; }
        public int? CurvedPoints { get; set; }
        public int? CurvedHitResolution { get; set; }

        // Custom spline settings. Curve time and values are normalized; Range,
        // SplineLateralScale, and SplineHeightScale turn them into local units.
        public AnimationCurve SplineForwardCurve { get; set; }
        public AnimationCurve SplineLateralCurve { get; set; }
        public AnimationCurve SplineHeightCurve { get; set; }
        public float? SplineLateralScale { get; set; }
        public float? SplineHeightScale { get; set; }
        public int? SplinePoints { get; set; }
        public int? SplineHitResolution { get; set; }
        public int? SplineDecalResolution { get; set; }

        // Target settings.
        public float? RadialSize { get; set; }
    }
}

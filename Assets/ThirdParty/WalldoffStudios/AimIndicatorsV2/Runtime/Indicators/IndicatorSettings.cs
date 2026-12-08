using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    [DisallowMultipleComponent]
    public class IndicatorSettings : MonoBehaviour
    {
        public IndicatorType IndicatorType;

        [SerializeField] private bool alwaysDisplayIndicator = false;
        [SerializeField] private bool useDecal;
        [SerializeField] private RenderingLayerMask decalRenderingLayerMask =
            RenderingLayerMask.defaultRenderingLayerMask;
        [SerializeField] private float decalProjectionDepth = 6.0f;
        [SerializeField] private float decalDrawDistance = 100.0f;
        [SerializeField, Range(0.0f, 1.0f)] private float decalFadeStart = 0.9f;
        [SerializeField, Range(0.0f, 180.0f)] private float decalAngleFadeStart = 35.0f;
        [SerializeField, Range(0.0f, 180.0f)] private float decalAngleFadeEnd = 45.0f;
        [SerializeField] private Transform endPointTarget;
        [SerializeField] private Texture2D mainTex;
        [SerializeField] private float range = 40.0f;
        [SerializeField] private float edgePadding = 0.5f;
        [SerializeField] private float radialSize = 20.0f;
        [SerializeField] private float fov = 60.0f;
        [SerializeField] private float fovLerpSpeed = 8.0f;
        [SerializeField] private float hitLerpSpeed = 12.0f;
        [SerializeField] private int raycasts = 45;
        [SerializeField] private float timeBetweenRaycasts;
        [SerializeField] private float minDistanceForUpdate = 0.001f;
        [SerializeField] private float lerpTime = 0.1f;
        [SerializeField] private LayerMask obstacleMask;
        [SerializeField] private bool useHitDetection = true;
        [SerializeField] private bool followSurface;
        [SerializeField] private LayerMask surfaceMask;
        [SerializeField] private float surfaceProbeDistance = 8.0f;
        [SerializeField] private float surfaceSampleDistance = 1.0f;
        [SerializeField] private float surfaceRayOffset = 0.08f;
        [SerializeField] private bool drawDebug = true;
        [SerializeField] private float height = 30.0f;
        [SerializeField] private bool adaptiveHeight = true;
        [SerializeField] private float heightPerDistance = 0.5f;
        [SerializeField] private float minHeight = 2.0f;
        [SerializeField] private float maxHeight = 40.0f;
        [SerializeField] private int parabolicPoints = 60;
        [SerializeField] private float textureTiling = 0.25f;
        [SerializeField] private bool extendToGround;
        [SerializeField] private LayerMask groundMask = Physics.DefaultRaycastLayers;
        [SerializeField] private float groundProbeDistance = 100.0f;
        [SerializeField] private float maxTotalRange = 80.0f;
        [SerializeField] private int groundCheckResolution = 32;
        [SerializeField] private float arcDegrees = 360.0f;
        [SerializeField] private CurvedIndicatorDirection curveDirection = CurvedIndicatorDirection.RIGHT;
        [SerializeField] private float ovalness = 1.0f;
        [SerializeField] private float thickness = 2.0f;
        [SerializeField] private int curvedPoints = 96;
        [SerializeField] private int curvedHitResolution = 32;
        [SerializeField] private AnimationCurve splineForwardCurve =
            AnimationCurve.Linear(0.0f, 0.0f, 1.0f, 1.0f);
        [SerializeField] private AnimationCurve splineLateralCurve =
            AnimationCurve.Linear(0.0f, 0.0f, 1.0f, 0.0f);
        [SerializeField] private AnimationCurve splineHeightCurve = new AnimationCurve(
            new Keyframe(0.0f, 0.0f, 0.0f, 4.0f),
            new Keyframe(0.5f, 1.0f, 0.0f, 0.0f),
            new Keyframe(1.0f, 0.0f, -4.0f, 0.0f));
        [SerializeField] private float splineLateralScale = 10.0f;
        [SerializeField] private float splineHeightScale = 8.0f;
        [SerializeField] private int splinePoints = 64;
        [SerializeField] private int splineHitResolution = 24;
        [SerializeField] private int splineDecalResolution = 24;
        [SerializeField] private float meshWidth = 4.0f;
        [SerializeField] private int maxBounces = 2;
        [SerializeField] private float distortion = 0.017f;
        [SerializeField] private float offset = 1.0f;
        [SerializeField] private float brightness = 1.0f;
        [SerializeField] private Color mainColor = Color.white;
        [SerializeField] private bool useFillEffect = true;
        [SerializeField] private Color fillColor = Color.cyan;
        [SerializeField] private float fillSpeed = 1.2f;

        public bool AlwaysDisplayIndicator
        {
            get => alwaysDisplayIndicator;
            set => alwaysDisplayIndicator = value;
        }

        /// <summary>
        /// Uses a URP <c>DecalProjector</c> instead of a flat mesh. All built-in
        /// indicator types support this backend in 3D.
        /// </summary>
        public bool UseDecal
        {
            get => useDecal;
            set => useDecal = value;
        }

        /// <summary>
        /// URP rendering layers allowed to receive the decal. Receiver Renderers
        /// need at least one matching bit; obstacle Renderers can omit those bits.
        /// </summary>
        public RenderingLayerMask DecalRenderingLayerMask
        {
            get
            {
                // Newly added serialized fields can deserialize as zero in older
                // scenes. A zero projector mask has no receivers, so migrate it to
                // Unity's default rendering layer.
                if (decalRenderingLayerMask.value == 0u)
                {
                    decalRenderingLayerMask =
                        RenderingLayerMask.defaultRenderingLayerMask;
                }
                return decalRenderingLayerMask;
            }
            set => decalRenderingLayerMask = value.value != 0u
                ? value
                : RenderingLayerMask.defaultRenderingLayerMask;
        }

        /// <summary>Total height of the projection volume around the indicator.</summary>
        public float DecalProjectionDepth
        {
            get => decalProjectionDepth;
            set => decalProjectionDepth = Mathf.Max(0.01f, value);
        }

        public float DecalDrawDistance
        {
            get => decalDrawDistance;
            set => decalDrawDistance = Mathf.Max(0.0f, value);
        }

        /// <summary>Normalized draw distance at which the projector starts fading.</summary>
        public float DecalFadeStart
        {
            get => decalFadeStart;
            set => decalFadeStart = Mathf.Clamp01(value);
        }

        /// <summary>
        /// Receiver angle at which fading begins. The terrain-oriented default
        /// keeps sloped surfaces while preventing UV smearing on near-vertical faces.
        /// </summary>
        public float DecalAngleFadeStart
        {
            get => decalAngleFadeStart;
            set
            {
                decalAngleFadeStart = Mathf.Clamp(value, 0.0f, 180.0f);
                decalAngleFadeEnd = Mathf.Max(decalAngleFadeEnd, decalAngleFadeStart);
            }
        }

        /// <summary>Receiver angle at which the decal is fully faded.</summary>
        public float DecalAngleFadeEnd
        {
            get => decalAngleFadeEnd;
            set => decalAngleFadeEnd = Mathf.Clamp(value, decalAngleFadeStart, 180.0f);
        }

        public Transform EndPointTarget
        {
            get => endPointTarget;
            set => endPointTarget = value;
        }

        public Texture2D MainTex
        {
            get => mainTex;
            set => mainTex = value;
        }

        public float Range
        {
            get => range;
            set => range = Mathf.Max(0.01f, value);
        }

        public float EdgePadding
        {
            get => edgePadding;
            set => edgePadding = Mathf.Max(0.0f, value);
        }

        public float RadialSize
        {
            get => radialSize;
            set => radialSize = Mathf.Max(0.01f, value);
        }

        /// <summary>
        /// Target field of view in degrees. Can be changed freely at runtime;
        /// cone indicators lerp to it without rebuilding their mesh.
        /// </summary>
        public float FOV
        {
            get => fov;
            set => fov = Mathf.Clamp(value, 1.0f, 360.0f);
        }

        public float FovLerpSpeed
        {
            get => fovLerpSpeed;
            set => fovLerpSpeed = Mathf.Max(0.01f, value);
        }

        public float HitLerpSpeed
        {
            get => hitLerpSpeed;
            set => hitLerpSpeed = Mathf.Max(0.01f, value);
        }

        public int Raycasts
        {
            get => raycasts;
            set => raycasts = Mathf.Clamp(value, 3, 360);
        }

        public float TimeBetweenRaycasts
        {
            get => timeBetweenRaycasts;
            set => timeBetweenRaycasts = Mathf.Max(0.0f, value);
        }

        public float MinDistanceForUpdate
        {
            get => minDistanceForUpdate;
            set => minDistanceForUpdate = Mathf.Max(0.0f, value);
        }

        public float LerpTime
        {
            get => lerpTime;
            set => lerpTime = Mathf.Clamp(value, 0.0001f, 1.0f);
        }

        public LayerMask ObstacleMask
        {
            get => obstacleMask;
            set => obstacleMask = value;
        }

        public bool UseHitDetection
        {
            get => useHitDetection;
            set => useHitDetection = value;
        }

        /// <summary>
        /// Projects 3D collision paths onto walkable surfaces before testing the
        /// obstacle mask. This keeps decal collision aligned with hills instead of
        /// casting through a fixed horizontal plane.
        /// </summary>
        public bool FollowSurface
        {
            get => followSurface;
            set => followSurface = value;
        }

        /// <summary>
        /// Walkable layers used only to find the surface profile. Keep these layers
        /// separate from <see cref="ObstacleMask"/> so terrain does not block the aim.
        /// </summary>
        public LayerMask SurfaceMask
        {
            get => surfaceMask;
            set => surfaceMask = value;
        }

        /// <summary>Vertical search distance both above and below each path sample.</summary>
        public float SurfaceProbeDistance
        {
            get => surfaceProbeDistance;
            set => surfaceProbeDistance = Mathf.Max(0.01f, value);
        }

        /// <summary>Maximum horizontal spacing between terrain profile samples.</summary>
        public float SurfaceSampleDistance
        {
            get => surfaceSampleDistance;
            set => surfaceSampleDistance = Mathf.Max(0.05f, value);
        }

        /// <summary>Height above the sampled surface used by obstacle rays.</summary>
        public float SurfaceRayOffset
        {
            get => surfaceRayOffset;
            set => surfaceRayOffset = Mathf.Max(0.0f, value);
        }

        public bool DrawDebug
        {
            get => drawDebug;
            set => drawDebug = value;
        }

        public float Height
        {
            get => height;
            set => height = Mathf.Max(0.01f, value);
        }

        public bool AdaptiveHeight
        {
            get => adaptiveHeight;
            set => adaptiveHeight = value;
        }

        public float HeightPerDistance
        {
            get => heightPerDistance;
            set => heightPerDistance = Mathf.Max(0.0f, value);
        }

        public float MinHeight
        {
            get => minHeight;
            set
            {
                minHeight = Mathf.Max(0.01f, value);
                maxHeight = Mathf.Max(maxHeight, minHeight);
            }
        }

        public float MaxHeight
        {
            get => maxHeight;
            set => maxHeight = Mathf.Max(minHeight, value);
        }

        public int ParabolicPoints
        {
            get => Mathf.Clamp(parabolicPoints, 4, 400);
            set => parabolicPoints = Mathf.Clamp(value, 4, 400);
        }

        public float TextureTiling
        {
            get => textureTiling;
            set => textureTiling = Mathf.Max(0.0f, value);
        }

        /// <summary>
        /// Extends a 3D parabolic trajectory to a lower surface instead of leaving
        /// its semantic endpoint floating at the origin's height.
        /// </summary>
        public bool ExtendToGround
        {
            get => extendToGround;
            set => extendToGround = value;
        }

        /// <summary>Walkable layers that can receive an extended trajectory.</summary>
        public LayerMask GroundMask
        {
            get => groundMask;
            set => groundMask = value;
        }

        /// <summary>
        /// Maximum downward search below the nominal parabolic endpoint. If no
        /// surface is found, the ballistic path continues until
        /// <see cref="MaxTotalRange"/>.
        /// </summary>
        public float GroundProbeDistance
        {
            get => groundProbeDistance;
            set => groundProbeDistance = Mathf.Max(0.01f, value);
        }

        /// <summary>
        /// Maximum indicator-local distance from the parabolic origin reached by an
        /// empty-air extension. The normal authored endpoint is never shortened.
        /// </summary>
        public float MaxTotalRange
        {
            get => Mathf.Max(Range, maxTotalRange);
            set => maxTotalRange = Mathf.Max(Range, value);
        }

        /// <summary>
        /// Segment count used to test the descending extension against the ground.
        /// This is independent from <see cref="ParabolicPoints"/> visual detail.
        /// </summary>
        public int GroundCheckResolution
        {
            get => Mathf.Clamp(groundCheckResolution, 1, 512);
            set => groundCheckResolution = Mathf.Clamp(value, 1, 512);
        }

        /// <summary>
        /// Sweep angle of a curved indicator in degrees. 360 degrees is a full
        /// ring; smaller values produce a shorter boomerang bend.
        /// </summary>
        public float ArcDegrees
        {
            get => arcDegrees;
            set => arcDegrees = Mathf.Clamp(value, 1.0f, 360.0f);
        }

        public CurvedIndicatorDirection CurveDirection
        {
            get => curveDirection;
            set => curveDirection = value;
        }

        /// <summary>
        /// Forward radius relative to the lateral radius. 1 is a circle, values
        /// below 1 make a wide, shallow oval, and values above 1 make a deep oval.
        /// </summary>
        public float Ovalness
        {
            get => ovalness;
            set => ovalness = Mathf.Clamp(value, 0.05f, 4.0f);
        }

        public float Thickness
        {
            get => thickness;
            set => thickness = Mathf.Max(0.01f, value);
        }

        public int CurvedPoints
        {
            get => Mathf.Clamp(curvedPoints, 4, 400);
            set => curvedPoints = Mathf.Clamp(value, 4, 400);
        }

        /// <summary>
        /// Number of centerline segments tested for curved-path collisions. A solve
        /// issues exactly this many raycasts; it is independent of visual smoothness.
        /// </summary>
        public int CurvedHitResolution
        {
            get => Mathf.Clamp(curvedHitResolution, 1, 512);
            set => curvedHitResolution = Mathf.Clamp(value, 1, 512);
        }

        /// <summary>
        /// Normalized forward displacement of a custom spline. Curve time is 0..1
        /// and the evaluated value is multiplied by <see cref="Range"/>.
        /// </summary>
        public AnimationCurve SplineForwardCurve
        {
            get => splineForwardCurve;
            set => splineForwardCurve = value ??
                throw new System.ArgumentNullException(nameof(value));
        }

        /// <summary>
        /// Normalized side-to-side displacement of a custom spline. The evaluated
        /// value is multiplied by <see cref="SplineLateralScale"/>.
        /// </summary>
        public AnimationCurve SplineLateralCurve
        {
            get => splineLateralCurve;
            set => splineLateralCurve = value ??
                throw new System.ArgumentNullException(nameof(value));
        }

        /// <summary>
        /// Normalized vertical displacement of a 3D custom spline. The default is
        /// a smooth parabolic-style arch and is ignored by 2D paths.
        /// </summary>
        public AnimationCurve SplineHeightCurve
        {
            get => splineHeightCurve;
            set => splineHeightCurve = value ??
                throw new System.ArgumentNullException(nameof(value));
        }

        public float SplineLateralScale
        {
            get => splineLateralScale;
            set => splineLateralScale = Mathf.Max(0.0f, value);
        }

        public float SplineHeightScale
        {
            get => splineHeightScale;
            set => splineHeightScale = Mathf.Max(0.0f, value);
        }

        /// <summary>Visual sample count; independent from collision accuracy.</summary>
        public int SplinePoints
        {
            get => Mathf.Clamp(splinePoints, 4, 400);
            set => splinePoints = Mathf.Clamp(value, 4, 400);
        }

        /// <summary>
        /// Exact number of centerline segment raycasts in each custom-path solve.
        /// Increase it for small colliders or sharp bends; decrease it to save CPU.
        /// </summary>
        public int SplineHitResolution
        {
            get => Mathf.Clamp(splineHitResolution, 1, 512);
            set => splineHitResolution = Mathf.Clamp(value, 1, 512);
        }

        /// <summary>
        /// Maximum number of pooled projector segments used by the custom spline's
        /// decal footprint. It does not affect mesh smoothness or collision casts.
        /// </summary>
        public int SplineDecalResolution
        {
            get => Mathf.Clamp(splineDecalResolution, 1, 128);
            set => splineDecalResolution = Mathf.Clamp(value, 1, 128);
        }

        public float MeshWidth
        {
            get => meshWidth;
            set => meshWidth = Mathf.Max(0.01f, value);
        }

        /// <summary>Maximum reflections for a line-bounce indicator.</summary>
        public int MaxBounces
        {
            get => Mathf.Clamp(maxBounces, 0, 16);
            set => maxBounces = Mathf.Clamp(value, 0, 16);
        }

        public float Distortion
        {
            get => distortion;
            set => distortion = Mathf.Max(0.0f, value);
        }

        public float Offset
        {
            get => offset;
            set => offset = value;
        }

        public float Brightness
        {
            get => brightness;
            set => brightness = Mathf.Max(0.0f, value);
        }

        public Color MainColor
        {
            get => mainColor;
            set => mainColor = value;
        }

        public bool UseFillEffect
        {
            get => useFillEffect;
            set => useFillEffect = value;
        }

        public Color FillColor
        {
            get => fillColor;
            set => fillColor = value;
        }

        public float FillSpeed
        {
            get => fillSpeed;
            set => fillSpeed = Mathf.Max(0.01f, value);
        }

        /// <summary>Applies only values explicitly supplied by the caller.</summary>
        public void Apply(IndicatorOptions options)
        {
            if (options.UseDecal.HasValue) UseDecal = options.UseDecal.Value;
            if (options.DecalRenderingLayerMask.HasValue)
                DecalRenderingLayerMask = options.DecalRenderingLayerMask.Value;
            if (options.DecalProjectionDepth.HasValue)
                DecalProjectionDepth = options.DecalProjectionDepth.Value;
            if (options.DecalDrawDistance.HasValue)
                DecalDrawDistance = options.DecalDrawDistance.Value;
            if (options.DecalFadeStart.HasValue)
                DecalFadeStart = options.DecalFadeStart.Value;
            if (options.DecalAngleFadeStart.HasValue)
                DecalAngleFadeStart = options.DecalAngleFadeStart.Value;
            if (options.DecalAngleFadeEnd.HasValue)
                DecalAngleFadeEnd = options.DecalAngleFadeEnd.Value;
            if (options.AlwaysDisplayIndicator.HasValue)
                AlwaysDisplayIndicator = options.AlwaysDisplayIndicator.Value;
            if (options.EndPointTarget != null) EndPointTarget = options.EndPointTarget;
            if (options.MainTexture != null) MainTex = options.MainTexture;
            if (options.Range.HasValue) Range = options.Range.Value;
            if (options.EdgePadding.HasValue) EdgePadding = options.EdgePadding.Value;
            if (options.RadialSize.HasValue) RadialSize = options.RadialSize.Value;
            if (options.FOV.HasValue) FOV = options.FOV.Value;
            if (options.FovLerpSpeed.HasValue) FovLerpSpeed = options.FovLerpSpeed.Value;
            if (options.HitLerpSpeed.HasValue) HitLerpSpeed = options.HitLerpSpeed.Value;
            if (options.Raycasts.HasValue) Raycasts = options.Raycasts.Value;
            if (options.TimeBetweenRaycasts.HasValue)
                TimeBetweenRaycasts = options.TimeBetweenRaycasts.Value;
            if (options.MinDistanceForUpdate.HasValue)
                MinDistanceForUpdate = options.MinDistanceForUpdate.Value;
            if (options.LerpTime.HasValue) LerpTime = options.LerpTime.Value;
            if (options.ObstacleMask.HasValue) ObstacleMask = options.ObstacleMask.Value;
            if (options.UseHitDetection.HasValue)
                UseHitDetection = options.UseHitDetection.Value;
            if (options.FollowSurface.HasValue)
                FollowSurface = options.FollowSurface.Value;
            if (options.SurfaceMask.HasValue) SurfaceMask = options.SurfaceMask.Value;
            if (options.SurfaceProbeDistance.HasValue)
                SurfaceProbeDistance = options.SurfaceProbeDistance.Value;
            if (options.SurfaceSampleDistance.HasValue)
                SurfaceSampleDistance = options.SurfaceSampleDistance.Value;
            if (options.SurfaceRayOffset.HasValue)
                SurfaceRayOffset = options.SurfaceRayOffset.Value;
            if (options.DrawDebug.HasValue) DrawDebug = options.DrawDebug.Value;
            if (options.Height.HasValue) Height = options.Height.Value;
            if (options.AdaptiveHeight.HasValue) AdaptiveHeight = options.AdaptiveHeight.Value;
            if (options.HeightPerDistance.HasValue)
                HeightPerDistance = options.HeightPerDistance.Value;
            if (options.MinHeight.HasValue) MinHeight = options.MinHeight.Value;
            if (options.MaxHeight.HasValue) MaxHeight = options.MaxHeight.Value;
            if (options.ParabolicPoints.HasValue)
                ParabolicPoints = options.ParabolicPoints.Value;
            if (options.TextureTiling.HasValue) TextureTiling = options.TextureTiling.Value;
            if (options.ExtendToGround.HasValue)
                ExtendToGround = options.ExtendToGround.Value;
            if (options.GroundMask.HasValue) GroundMask = options.GroundMask.Value;
            if (options.GroundProbeDistance.HasValue)
                GroundProbeDistance = options.GroundProbeDistance.Value;
            if (options.MaxTotalRange.HasValue)
                MaxTotalRange = options.MaxTotalRange.Value;
            if (options.GroundCheckResolution.HasValue)
                GroundCheckResolution = options.GroundCheckResolution.Value;
            if (options.ArcDegrees.HasValue) ArcDegrees = options.ArcDegrees.Value;
            if (options.CurveDirection.HasValue)
                CurveDirection = options.CurveDirection.Value;
            if (options.Ovalness.HasValue) Ovalness = options.Ovalness.Value;
            if (options.Thickness.HasValue) Thickness = options.Thickness.Value;
            if (options.CurvedPoints.HasValue)
                CurvedPoints = options.CurvedPoints.Value;
            if (options.CurvedHitResolution.HasValue)
                CurvedHitResolution = options.CurvedHitResolution.Value;
            if (options.SplineForwardCurve != null)
                SplineForwardCurve = options.SplineForwardCurve;
            if (options.SplineLateralCurve != null)
                SplineLateralCurve = options.SplineLateralCurve;
            if (options.SplineHeightCurve != null)
                SplineHeightCurve = options.SplineHeightCurve;
            if (options.SplineLateralScale.HasValue)
                SplineLateralScale = options.SplineLateralScale.Value;
            if (options.SplineHeightScale.HasValue)
                SplineHeightScale = options.SplineHeightScale.Value;
            if (options.SplinePoints.HasValue)
                SplinePoints = options.SplinePoints.Value;
            if (options.SplineHitResolution.HasValue)
                SplineHitResolution = options.SplineHitResolution.Value;
            if (options.SplineDecalResolution.HasValue)
                SplineDecalResolution = options.SplineDecalResolution.Value;
            if (options.MeshWidth.HasValue) MeshWidth = options.MeshWidth.Value;
            if (options.MaxBounces.HasValue) MaxBounces = options.MaxBounces.Value;
            if (options.Distortion.HasValue) Distortion = options.Distortion.Value;
            if (options.Offset.HasValue) Offset = options.Offset.Value;
            if (options.Brightness.HasValue) Brightness = options.Brightness.Value;
            if (options.MainColor.HasValue) MainColor = options.MainColor.Value;
            if (options.UseFillEffect.HasValue) UseFillEffect = options.UseFillEffect.Value;
            if (options.FillColor.HasValue) FillColor = options.FillColor.Value;
            if (options.FillSpeed.HasValue) FillSpeed = options.FillSpeed.Value;
        }

        /// <summary>
        /// Creates the helper target required by a parabolic indicator. Factories call
        /// this automatically, so code-created parabolic indicators need no extra setup.
        /// </summary>
        public Transform CreateDefaultEndPointTarget()
        {
            if (endPointTarget != null) return endPointTarget;

            var targetObject = new GameObject("Aim Indicator End Point");
            endPointTarget = targetObject.transform;
            endPointTarget.SetParent(transform, false);
            endPointTarget.localPosition = Vector3.forward * Range;
            return endPointTarget;
        }

        private static AnimationCurve CreateDefaultSplineForwardCurve()
        {
            return AnimationCurve.Linear(0.0f, 0.0f, 1.0f, 1.0f);
        }

        private static AnimationCurve CreateDefaultSplineLateralCurve()
        {
            return AnimationCurve.Linear(0.0f, 0.0f, 1.0f, 0.0f);
        }

        private static AnimationCurve CreateDefaultSplineHeightCurve()
        {
            return new AnimationCurve(
                new Keyframe(0.0f, 0.0f, 0.0f, 4.0f),
                new Keyframe(0.5f, 1.0f, 0.0f, 0.0f),
                new Keyframe(1.0f, 0.0f, -4.0f, 0.0f));
        }

        private void OnValidate()
        {
            DecalRenderingLayerMask = decalRenderingLayerMask;
            DecalProjectionDepth = decalProjectionDepth;
            DecalDrawDistance = decalDrawDistance;
            DecalFadeStart = decalFadeStart;
            DecalAngleFadeStart = decalAngleFadeStart;
            DecalAngleFadeEnd = decalAngleFadeEnd;
            Range = range;
            EdgePadding = edgePadding;
            RadialSize = radialSize;
            FOV = fov;
            FovLerpSpeed = fovLerpSpeed;
            HitLerpSpeed = hitLerpSpeed;
            Raycasts = raycasts;
            TimeBetweenRaycasts = timeBetweenRaycasts;
            MinDistanceForUpdate = minDistanceForUpdate;
            LerpTime = lerpTime;
            SurfaceProbeDistance = surfaceProbeDistance;
            SurfaceSampleDistance = surfaceSampleDistance;
            SurfaceRayOffset = surfaceRayOffset;
            Height = height;
            HeightPerDistance = heightPerDistance;
            MinHeight = minHeight;
            MaxHeight = maxHeight;
            ParabolicPoints = parabolicPoints;
            TextureTiling = textureTiling;
            GroundProbeDistance = groundProbeDistance;
            MaxTotalRange = maxTotalRange;
            GroundCheckResolution = groundCheckResolution;
            ArcDegrees = arcDegrees;
            Ovalness = ovalness;
            Thickness = thickness;
            CurvedPoints = curvedPoints;
            CurvedHitResolution = curvedHitResolution;
            SplineForwardCurve = splineForwardCurve;
            SplineLateralCurve = splineLateralCurve;
            SplineHeightCurve = splineHeightCurve;
            SplineLateralScale = splineLateralScale;
            SplineHeightScale = splineHeightScale;
            SplinePoints = splinePoints;
            SplineHitResolution = splineHitResolution;
            SplineDecalResolution = splineDecalResolution;
            MeshWidth = meshWidth;
            MaxBounces = maxBounces;
            Distortion = distortion;
            Brightness = brightness;
            FillSpeed = fillSpeed;
        }
    }
}

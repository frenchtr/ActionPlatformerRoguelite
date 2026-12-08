using System;
using System.Collections.Generic;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>Where a child indicator is attached inside a combination.</summary>
    public enum IndicatorAttachmentPoint
    {
        /// <summary>The combination's root transform.</summary>
        COMBINATION_ROOT = 0,
        /// <summary>The referenced indicator's origin.</summary>
        INDICATOR_ORIGIN = 1,
        /// <summary>The referenced indicator's live end point.</summary>
        INDICATOR_END = 2,
    }

    /// <summary>
    /// Portable reference used by JSON combinations. Resources paths work directly
    /// in a player; project tooling may additionally embed textures as PNG data. The
    /// editor GUID is only an authoring convenience and is ignored in a player build.
    /// </summary>
    [Serializable]
    public sealed class IndicatorAssetReference
    {
        public string resourcesPath = string.Empty;
        public string editorAssetGuid = string.Empty;
        public string embeddedPngBase64 = string.Empty;
        public string displayName = string.Empty;
        public TextureWrapMode textureWrapMode = TextureWrapMode.Repeat;
        public FilterMode textureFilterMode = FilterMode.Bilinear;
        public int textureAnisoLevel = 1;
        public bool textureMipMaps = true;

        public bool IsEmpty =>
            string.IsNullOrWhiteSpace(resourcesPath) &&
            string.IsNullOrWhiteSpace(editorAssetGuid) &&
            string.IsNullOrWhiteSpace(embeddedPngBase64);

        public bool HasRuntimeValue =>
            string.IsNullOrWhiteSpace(resourcesPath) == false ||
            string.IsNullOrWhiteSpace(embeddedPngBase64) == false;

        public void Clear()
        {
            resourcesPath = string.Empty;
            editorAssetGuid = string.Empty;
            embeddedPngBase64 = string.Empty;
            displayName = string.Empty;
            textureWrapMode = TextureWrapMode.Repeat;
            textureFilterMode = FilterMode.Bilinear;
            textureAnisoLevel = 1;
            textureMipMaps = true;
        }

        public IndicatorAssetReference Clone()
        {
            return new IndicatorAssetReference
            {
                resourcesPath = resourcesPath,
                editorAssetGuid = editorAssetGuid,
                embeddedPngBase64 = embeddedPngBase64,
                displayName = displayName,
                textureWrapMode = textureWrapMode,
                textureFilterMode = textureFilterMode,
                textureAnisoLevel = textureAnisoLevel,
                textureMipMaps = textureMipMaps,
            };
        }
    }

    /// <summary>A JSON-friendly representation of a Unity keyframe.</summary>
    [Serializable]
    public sealed class IndicatorCurveKeyConfig
    {
        public float time;
        public float value;
        public float inTangent;
        public float outTangent;
        public float inWeight;
        public float outWeight;
        public WeightedMode weightedMode;

        public static IndicatorCurveKeyConfig FromKeyframe(Keyframe key)
        {
            return new IndicatorCurveKeyConfig
            {
                time = key.time,
                value = key.value,
                inTangent = key.inTangent,
                outTangent = key.outTangent,
                inWeight = key.inWeight,
                outWeight = key.outWeight,
                weightedMode = key.weightedMode,
            };
        }

        public Keyframe ToKeyframe()
        {
            var key = new Keyframe(
                time,
                value,
                inTangent,
                outTangent,
                inWeight,
                outWeight)
            {
                weightedMode = weightedMode,
            };
            return key;
        }
    }

    /// <summary>Portable AnimationCurve data used by custom spline indicators.</summary>
    [Serializable]
    public sealed class IndicatorCurveConfig
    {
        public WrapMode preWrapMode = WrapMode.ClampForever;
        public WrapMode postWrapMode = WrapMode.ClampForever;
        public List<IndicatorCurveKeyConfig> keys = new List<IndicatorCurveKeyConfig>();

        public static IndicatorCurveConfig FromAnimationCurve(AnimationCurve curve)
        {
            var result = new IndicatorCurveConfig();
            if (curve == null) return result;

            result.preWrapMode = curve.preWrapMode;
            result.postWrapMode = curve.postWrapMode;
            Keyframe[] sourceKeys = curve.keys;
            for (int i = 0; i < sourceKeys.Length; i++)
                result.keys.Add(IndicatorCurveKeyConfig.FromKeyframe(sourceKeys[i]));
            return result;
        }

        public static IndicatorCurveConfig Linear(
            float startTime,
            float startValue,
            float endTime,
            float endValue)
        {
            return FromAnimationCurve(AnimationCurve.Linear(
                startTime,
                startValue,
                endTime,
                endValue));
        }

        public AnimationCurve ToAnimationCurve()
        {
            if (keys == null || keys.Count == 0)
                return AnimationCurve.Linear(0.0f, 0.0f, 1.0f, 1.0f);

            var runtimeKeys = new Keyframe[keys.Count];
            for (int i = 0; i < keys.Count; i++)
            {
                runtimeKeys[i] = keys[i] != null
                    ? keys[i].ToKeyframe()
                    : new Keyframe(i, 0.0f);
            }

            var curve = new AnimationCurve(runtimeKeys)
            {
                preWrapMode = preWrapMode,
                postWrapMode = postWrapMode,
            };
            return curve;
        }

        public IndicatorCurveConfig Clone()
        {
            return FromAnimationCurve(ToAnimationCurve());
        }
    }

    /// <summary>
    /// Complete, concrete indicator settings. Unlike <see cref="IndicatorOptions"/>,
    /// every value is present so a JSON file always recreates the authored result
    /// rather than depending on package defaults that may change in a later release.
    /// </summary>
    [Serializable]
    public sealed class IndicatorSettingsConfig
    {
        // Shared visibility and decal settings.
        public bool alwaysDisplayIndicator;
        public bool useDecal;
        public uint decalRenderingLayerMask = 1u;
        public float decalProjectionDepth = 6.0f;
        public float decalDrawDistance = 100.0f;
        public float decalFadeStart = 0.9f;
        public float decalAngleFadeStart = 35.0f;
        public float decalAngleFadeEnd = 45.0f;

        // Shared appearance and dimensions.
        public float range = 40.0f;
        public float edgePadding = 0.5f;
        public float radialSize = 20.0f;
        public float offset = 1.0f;
        public float brightness = 1.0f;
        public Color mainColor = Color.white;
        public bool useFillEffect = true;
        public Color fillColor = Color.cyan;
        public float fillSpeed = 1.2f;

        // Collision.
        public int raycasts = 45;
        public float timeBetweenRaycasts;
        public float minDistanceForUpdate = 0.001f;
        public float lerpTime = 0.1f;
        public int obstacleMask;
        public bool useHitDetection = true;
        public bool followSurface;
        public int surfaceMask;
        public float surfaceProbeDistance = 8.0f;
        public float surfaceSampleDistance = 1.0f;
        public float surfaceRayOffset = 0.08f;
        public bool drawDebug = true;

        // Cone.
        public float fov = 60.0f;
        public float fovLerpSpeed = 8.0f;
        public float hitLerpSpeed = 12.0f;
        public float distortion = 0.017f;

        // Line and line bounce.
        public float meshWidth = 4.0f;
        public int maxBounces = 2;

        // Parabolic.
        public float height = 30.0f;
        public bool adaptiveHeight = true;
        public float heightPerDistance = 0.5f;
        public float minHeight = 2.0f;
        public float maxHeight = 40.0f;
        public int parabolicPoints = 60;
        public float textureTiling = 0.25f;
        public Vector2 parabolicEndPointOffset = Vector2.zero;
        public bool extendToGround;
        public int groundMask = Physics.DefaultRaycastLayers;
        public float groundProbeDistance = 100.0f;
        public float maxTotalRange = 80.0f;
        public int groundCheckResolution = 32;

        // Curved.
        public float arcDegrees = 360.0f;
        public CurvedIndicatorDirection curveDirection = CurvedIndicatorDirection.RIGHT;
        public float ovalness = 1.0f;
        public float thickness = 2.0f;
        public int curvedPoints = 96;
        public int curvedHitResolution = 32;

        // Custom spline.
        public IndicatorCurveConfig splineForwardCurve =
            IndicatorCurveConfig.Linear(0.0f, 0.0f, 1.0f, 1.0f);
        public IndicatorCurveConfig splineLateralCurve =
            IndicatorCurveConfig.Linear(0.0f, 0.0f, 1.0f, 0.0f);
        public IndicatorCurveConfig splineHeightCurve = CreateDefaultHeightCurve();
        public float splineLateralScale = 10.0f;
        public float splineHeightScale = 8.0f;
        public int splinePoints = 64;
        public int splineHitResolution = 24;
        public int splineDecalResolution = 24;

        private static IndicatorCurveConfig CreateDefaultHeightCurve()
        {
            return IndicatorCurveConfig.FromAnimationCurve(new AnimationCurve(
                new Keyframe(0.0f, 0.0f, 0.0f, 4.0f),
                new Keyframe(0.5f, 1.0f, 0.0f, 0.0f),
                new Keyframe(1.0f, 0.0f, -4.0f, 0.0f)));
        }

        internal void Normalize()
        {
            if (splineForwardCurve == null)
                splineForwardCurve = IndicatorCurveConfig.Linear(0.0f, 0.0f, 1.0f, 1.0f);
            if (splineLateralCurve == null)
                splineLateralCurve = IndicatorCurveConfig.Linear(0.0f, 0.0f, 1.0f, 0.0f);
            if (splineHeightCurve == null)
                splineHeightCurve = CreateDefaultHeightCurve();
            if (decalRenderingLayerMask == 0u)
            {
                decalRenderingLayerMask =
                    RenderingLayerMask.defaultRenderingLayerMask.value;
            }
            range = Mathf.Max(0.01f, range);
            if (groundProbeDistance <= 0.0f) groundProbeDistance = 100.0f;
            if (maxTotalRange <= 0.0f)
                maxTotalRange = Mathf.Max(80.0f, range * 2.0f);
            if (groundCheckResolution <= 0) groundCheckResolution = 32;
            groundProbeDistance = Mathf.Max(0.01f, groundProbeDistance);
            maxTotalRange = Mathf.Max(range, maxTotalRange);
            groundCheckResolution = Mathf.Clamp(groundCheckResolution, 1, 512);
        }

        /// <summary>Captures every effective value from a live indicator.</summary>
        public static IndicatorSettingsConfig FromSettings(IndicatorSettings source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            return new IndicatorSettingsConfig
            {
                alwaysDisplayIndicator = source.AlwaysDisplayIndicator,
                useDecal = source.UseDecal,
                decalRenderingLayerMask = source.DecalRenderingLayerMask.value,
                decalProjectionDepth = source.DecalProjectionDepth,
                decalDrawDistance = source.DecalDrawDistance,
                decalFadeStart = source.DecalFadeStart,
                decalAngleFadeStart = source.DecalAngleFadeStart,
                decalAngleFadeEnd = source.DecalAngleFadeEnd,
                range = source.Range,
                edgePadding = source.EdgePadding,
                radialSize = source.RadialSize,
                offset = source.Offset,
                brightness = source.Brightness,
                mainColor = source.MainColor,
                useFillEffect = source.UseFillEffect,
                fillColor = source.FillColor,
                fillSpeed = source.FillSpeed,
                raycasts = source.Raycasts,
                timeBetweenRaycasts = source.TimeBetweenRaycasts,
                minDistanceForUpdate = source.MinDistanceForUpdate,
                lerpTime = source.LerpTime,
                obstacleMask = source.ObstacleMask.value,
                useHitDetection = source.UseHitDetection,
                followSurface = source.FollowSurface,
                surfaceMask = source.SurfaceMask.value,
                surfaceProbeDistance = source.SurfaceProbeDistance,
                surfaceSampleDistance = source.SurfaceSampleDistance,
                surfaceRayOffset = source.SurfaceRayOffset,
                drawDebug = source.DrawDebug,
                fov = source.FOV,
                fovLerpSpeed = source.FovLerpSpeed,
                hitLerpSpeed = source.HitLerpSpeed,
                distortion = source.Distortion,
                meshWidth = source.MeshWidth,
                maxBounces = source.MaxBounces,
                height = source.Height,
                adaptiveHeight = source.AdaptiveHeight,
                heightPerDistance = source.HeightPerDistance,
                minHeight = source.MinHeight,
                maxHeight = source.MaxHeight,
                parabolicPoints = source.ParabolicPoints,
                textureTiling = source.TextureTiling,
                parabolicEndPointOffset = source.EndPointTarget != null
                    ? new Vector2(
                        source.EndPointTarget.localPosition.x,
                        source.EndPointTarget.localPosition.y)
                    : Vector2.zero,
                extendToGround = source.ExtendToGround,
                groundMask = source.GroundMask.value,
                groundProbeDistance = source.GroundProbeDistance,
                maxTotalRange = source.MaxTotalRange,
                groundCheckResolution = source.GroundCheckResolution,
                arcDegrees = source.ArcDegrees,
                curveDirection = source.CurveDirection,
                ovalness = source.Ovalness,
                thickness = source.Thickness,
                curvedPoints = source.CurvedPoints,
                curvedHitResolution = source.CurvedHitResolution,
                splineForwardCurve = IndicatorCurveConfig.FromAnimationCurve(
                    source.SplineForwardCurve),
                splineLateralCurve = IndicatorCurveConfig.FromAnimationCurve(
                    source.SplineLateralCurve),
                splineHeightCurve = IndicatorCurveConfig.FromAnimationCurve(
                    source.SplineHeightCurve),
                splineLateralScale = source.SplineLateralScale,
                splineHeightScale = source.SplineHeightScale,
                splinePoints = source.SplinePoints,
                splineHitResolution = source.SplineHitResolution,
                splineDecalResolution = source.SplineDecalResolution,
            };
        }

        /// <summary>Converts this complete snapshot into factory options.</summary>
        public IndicatorOptions ToOptions(Texture2D texture = null, Material material = null)
        {
            Normalize();
            return new IndicatorOptions
            {
                Material = material,
                MainTexture = texture,
                AlwaysDisplayIndicator = alwaysDisplayIndicator,
                UseDecal = useDecal,
                DecalRenderingLayerMask = decalRenderingLayerMask,
                DecalProjectionDepth = decalProjectionDepth,
                DecalDrawDistance = decalDrawDistance,
                DecalFadeStart = decalFadeStart,
                DecalAngleFadeStart = decalAngleFadeStart,
                DecalAngleFadeEnd = decalAngleFadeEnd,
                Range = range,
                EdgePadding = edgePadding,
                RadialSize = radialSize,
                Offset = offset,
                Brightness = brightness,
                MainColor = mainColor,
                UseFillEffect = useFillEffect,
                FillColor = fillColor,
                FillSpeed = fillSpeed,
                Raycasts = raycasts,
                TimeBetweenRaycasts = timeBetweenRaycasts,
                MinDistanceForUpdate = minDistanceForUpdate,
                LerpTime = lerpTime,
                ObstacleMask = (LayerMask)obstacleMask,
                UseHitDetection = useHitDetection,
                FollowSurface = followSurface,
                SurfaceMask = (LayerMask)surfaceMask,
                SurfaceProbeDistance = surfaceProbeDistance,
                SurfaceSampleDistance = surfaceSampleDistance,
                SurfaceRayOffset = surfaceRayOffset,
                DrawDebug = drawDebug,
                FOV = fov,
                FovLerpSpeed = fovLerpSpeed,
                HitLerpSpeed = hitLerpSpeed,
                Distortion = distortion,
                MeshWidth = meshWidth,
                MaxBounces = maxBounces,
                Height = height,
                AdaptiveHeight = adaptiveHeight,
                HeightPerDistance = heightPerDistance,
                MinHeight = minHeight,
                MaxHeight = maxHeight,
                ParabolicPoints = parabolicPoints,
                TextureTiling = textureTiling,
                ExtendToGround = extendToGround,
                GroundMask = (LayerMask)groundMask,
                GroundProbeDistance = groundProbeDistance,
                MaxTotalRange = maxTotalRange,
                GroundCheckResolution = groundCheckResolution,
                ArcDegrees = arcDegrees,
                CurveDirection = curveDirection,
                Ovalness = ovalness,
                Thickness = thickness,
                CurvedPoints = curvedPoints,
                CurvedHitResolution = curvedHitResolution,
                SplineForwardCurve = splineForwardCurve.ToAnimationCurve(),
                SplineLateralCurve = splineLateralCurve.ToAnimationCurve(),
                SplineHeightCurve = splineHeightCurve.ToAnimationCurve(),
                SplineLateralScale = splineLateralScale,
                SplineHeightScale = splineHeightScale,
                SplinePoints = splinePoints,
                SplineHitResolution = splineHitResolution,
                SplineDecalResolution = splineDecalResolution,
            };
        }

        public IndicatorSettingsConfig Clone()
        {
            return JsonUtility.FromJson<IndicatorSettingsConfig>(
                JsonUtility.ToJson(this));
        }
    }

    /// <summary>One indicator and its place in a combination hierarchy.</summary>
    [Serializable]
    public sealed class IndicatorNodeConfig
    {
        public string id = string.Empty;
        public string name = "Indicator";
        public IndicatorType type = IndicatorType.CONE;
        public bool active = true;
        public bool visibleOnSpawn = true;
        public float initialFillAmount;
        public bool is2D;

        public string parentId = string.Empty;
        public IndicatorAttachmentPoint attachmentPoint =
            IndicatorAttachmentPoint.COMBINATION_ROOT;
        public bool alignWithEndDirection = true;

        public Vector3 localPosition = Vector3.zero;
        public Quaternion localRotation = Quaternion.identity;
        public Vector3 localScale = Vector3.one;

        public IndicatorSettingsConfig settings = new IndicatorSettingsConfig();
        public IndicatorAssetReference texture = new IndicatorAssetReference();
        public IndicatorAssetReference material = new IndicatorAssetReference();

        public static IndicatorNodeConfig Create(
            IndicatorType type,
            string displayName = null)
        {
            return new IndicatorNodeConfig
            {
                id = Guid.NewGuid().ToString("N"),
                type = type,
                name = string.IsNullOrWhiteSpace(displayName)
                    ? GetDefaultName(type)
                    : displayName,
            };
        }

        internal void Normalize()
        {
            if (string.IsNullOrWhiteSpace(id)) id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrWhiteSpace(name)) name = GetDefaultName(type);
            if (settings == null) settings = new IndicatorSettingsConfig();
            settings.Normalize();
            if (texture == null) texture = new IndicatorAssetReference();
            if (material == null) material = new IndicatorAssetReference();
            if (localScale == Vector3.zero) localScale = Vector3.one;
            initialFillAmount = Mathf.Clamp01(initialFillAmount);

            if (string.IsNullOrWhiteSpace(parentId))
            {
                parentId = string.Empty;
                attachmentPoint = IndicatorAttachmentPoint.COMBINATION_ROOT;
            }
            else if (attachmentPoint == IndicatorAttachmentPoint.COMBINATION_ROOT)
            {
                attachmentPoint = IndicatorAttachmentPoint.INDICATOR_ORIGIN;
            }
        }

        public IndicatorNodeConfig AtRoot()
        {
            parentId = string.Empty;
            attachmentPoint = IndicatorAttachmentPoint.COMBINATION_ROOT;
            return this;
        }

        public IndicatorNodeConfig AtOriginOf(IndicatorNodeConfig parent)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            parentId = parent.id;
            attachmentPoint = IndicatorAttachmentPoint.INDICATOR_ORIGIN;
            return this;
        }

        public IndicatorNodeConfig AtEndOf(
            IndicatorNodeConfig parent,
            bool alignDirection = true)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            parentId = parent.id;
            attachmentPoint = IndicatorAttachmentPoint.INDICATOR_END;
            alignWithEndDirection = alignDirection;
            return this;
        }

        public IndicatorNodeConfig WithPosition(Vector3 position)
        {
            localPosition = position;
            return this;
        }

        public IndicatorNodeConfig WithRotation(Quaternion rotation)
        {
            localRotation = rotation;
            return this;
        }

        public IndicatorNodeConfig WithScale(Vector3 scale)
        {
            localScale = scale;
            return this;
        }

        public IndicatorNodeConfig WithRange(float value)
        {
            settings.range = value;
            return this;
        }

        public IndicatorNodeConfig WithColor(Color value)
        {
            settings.mainColor = value;
            return this;
        }

        public IndicatorNodeConfig WithTextureResource(string resourcesPath)
        {
            texture.resourcesPath = resourcesPath ?? string.Empty;
            return this;
        }

        public IndicatorNodeConfig Clone(bool createNewId = false)
        {
            IndicatorNodeConfig clone = JsonUtility.FromJson<IndicatorNodeConfig>(
                JsonUtility.ToJson(this));
            if (createNewId) clone.id = Guid.NewGuid().ToString("N");
            clone.Normalize();
            return clone;
        }

        public static string GetDefaultName(IndicatorType type)
        {
            switch (type)
            {
                case IndicatorType.CONE:
                    return "Cone Indicator";
                case IndicatorType.LINE:
                    return "Line Indicator";
                case IndicatorType.LINE_BOUNCE:
                    return "Line Bounce Indicator";
                case IndicatorType.PARABOLIC:
                    return "Parabolic Indicator";
                case IndicatorType.TARGET:
                    return "Target Indicator";
                case IndicatorType.CURVED:
                    return "Curved Indicator";
                case IndicatorType.CUSTOM:
                    return "Custom Spline Indicator";
                default:
                    return "Indicator";
            }
        }
    }

    /// <summary>Result returned by combination validation.</summary>
    public sealed class IndicatorCombinationValidationResult
    {
        private readonly List<string> errors = new List<string>();
        private readonly List<string> warnings = new List<string>();

        public IReadOnlyList<string> Errors => errors;
        public IReadOnlyList<string> Warnings => warnings;
        public bool IsValid => errors.Count == 0;

        internal void AddError(string message) => errors.Add(message);
        internal void AddWarning(string message) => warnings.Add(message);

        public string GetMessage()
        {
            var lines = new List<string>();
            for (int i = 0; i < errors.Count; i++) lines.Add("Error: " + errors[i]);
            for (int i = 0; i < warnings.Count; i++) lines.Add("Warning: " + warnings[i]);
            return string.Join("\n", lines);
        }
    }

    /// <summary>
    /// Serializable recipe for a complete hierarchy of indicators. It can be kept
    /// in a ScriptableObject, exported as JSON/TXT, sent over a network, or built in
    /// code and passed directly to <see cref="IndicatorCombinationFactory"/>.
    /// </summary>
    [Serializable]
    public sealed class IndicatorCombinationConfig
    {
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;
        public string name = "New Indicator Combination";
        public float initialAimAmount = 1.0f;
        public List<IndicatorNodeConfig> indicators = new List<IndicatorNodeConfig>();

        public static IndicatorCombinationConfig Create(string combinationName = null)
        {
            return new IndicatorCombinationConfig
            {
                name = string.IsNullOrWhiteSpace(combinationName)
                    ? "New Indicator Combination"
                    : combinationName,
            };
        }

        /// <summary>Adds a root-level indicator and returns it for optional chaining.</summary>
        public IndicatorNodeConfig AddIndicator(
            IndicatorType type,
            string displayName = null)
        {
            Normalize();
            IndicatorNodeConfig node = IndicatorNodeConfig.Create(type, displayName);
            indicators.Add(node);
            return node;
        }

        /// <summary>Adds an indicator attached to another indicator's live end.</summary>
        public IndicatorNodeConfig AddAtEnd(
            IndicatorType type,
            IndicatorNodeConfig parent,
            string displayName = null,
            bool alignDirection = true)
        {
            IndicatorNodeConfig node = AddIndicator(type, displayName);
            return node.AtEndOf(parent, alignDirection);
        }

        /// <summary>
        /// Creates the common trajectory + landing marker combination in one call.
        /// </summary>
        public static IndicatorCombinationConfig CreateArcWithLandingTarget(
            string combinationName = "Arc With Landing Target")
        {
            IndicatorCombinationConfig config = Create(combinationName);
            IndicatorNodeConfig arc = config.AddIndicator(
                IndicatorType.PARABOLIC,
                "Trajectory");
            IndicatorNodeConfig target = config.AddAtEnd(
                IndicatorType.TARGET,
                arc,
                "Landing Spot",
                false);
            target.settings.radialSize = 4.0f;
            target.localPosition = new Vector3(0.0f, 0.02f, 0.0f);
            return config;
        }

        public void Normalize()
        {
            bool legacyWithoutVersion = version <= 0;
            if (version < CurrentVersion) version = CurrentVersion;
            if (string.IsNullOrWhiteSpace(name)) name = "Indicator Combination";
            if (legacyWithoutVersion && initialAimAmount <= 0.0f)
                initialAimAmount = 1.0f;
            initialAimAmount = Mathf.Clamp(initialAimAmount, 0.1f, 1.0f);
            if (indicators == null) indicators = new List<IndicatorNodeConfig>();
            for (int i = 0; i < indicators.Count; i++)
            {
                if (indicators[i] == null)
                    indicators[i] = IndicatorNodeConfig.Create(IndicatorType.CONE);
                indicators[i].Normalize();
            }
        }

        public IndicatorCombinationValidationResult Validate()
        {
            Normalize();
            var result = new IndicatorCombinationValidationResult();
            if (version > CurrentVersion)
            {
                result.AddError(
                    $"Config version {version} is newer than supported version " +
                    $"{CurrentVersion}.");
            }

            var nodesById = new Dictionary<string, IndicatorNodeConfig>();
            for (int i = 0; i < indicators.Count; i++)
            {
                IndicatorNodeConfig node = indicators[i];
                string label = $"Indicator {i + 1} ('{node.name}')";
                if (Enum.IsDefined(typeof(IndicatorType), node.type) == false)
                    result.AddError($"{label} has unknown type value {(int)node.type}.");
                if (Enum.IsDefined(
                        typeof(IndicatorAttachmentPoint),
                        node.attachmentPoint) == false)
                {
                    result.AddError(
                        $"{label} has unknown attachment value " +
                        $"{(int)node.attachmentPoint}.");
                }
                if (nodesById.ContainsKey(node.id))
                    result.AddError($"{label} duplicates id '{node.id}'.");
                else
                    nodesById.Add(node.id, node);

                if (node.is2D && node.settings.useDecal)
                    result.AddError($"{label} combines 2D mode with a URP decal.");
                if (node.type == IndicatorType.PARABOLIC &&
                    node.settings.extendToGround)
                {
                    if (node.is2D)
                    {
                        result.AddWarning(
                            $"{label}'s lower-ground extension is ignored in 2D mode.");
                    }
                    if (node.settings.groundMask == 0)
                    {
                        result.AddWarning(
                            $"{label}'s ground mask is empty; its trajectory will " +
                            "use the max-total-range fallback.");
                    }
                }
                if (node.localScale.x == 0.0f || node.localScale.y == 0.0f ||
                    node.localScale.z == 0.0f)
                {
                    result.AddWarning($"{label} has a zero local scale axis.");
                }
                if (node.material != null && node.material.IsEmpty == false &&
                    node.material.HasRuntimeValue == false)
                {
                    result.AddWarning(
                        $"{label}'s material only has an editor GUID. Put custom " +
                        "materials under a Resources folder for player builds.");
                }
                if (node.texture != null && node.texture.IsEmpty == false &&
                    node.texture.HasRuntimeValue == false)
                {
                    result.AddWarning(
                        $"{label}'s texture only has an editor GUID. Embed it or put " +
                        "it under a Resources folder before using the config in a player.");
                }
            }

            for (int i = 0; i < indicators.Count; i++)
            {
                IndicatorNodeConfig node = indicators[i];
                if (node.attachmentPoint == IndicatorAttachmentPoint.COMBINATION_ROOT)
                {
                    if (string.IsNullOrWhiteSpace(node.parentId) == false)
                    {
                        result.AddError(
                            $"'{node.name}' is marked as a root but also references a parent.");
                    }
                    continue;
                }

                if (string.IsNullOrWhiteSpace(node.parentId))
                {
                    result.AddError($"'{node.name}' has an attachment but no parent id.");
                }
                else if (nodesById.ContainsKey(node.parentId) == false)
                {
                    result.AddError(
                        $"'{node.name}' references missing parent id '{node.parentId}'.");
                }
                else if (node.parentId == node.id)
                {
                    result.AddError($"'{node.name}' cannot be its own parent.");
                }
            }

            DetectCycles(nodesById, result);
            if (indicators.Count == 0)
                result.AddWarning("The combination contains no indicators.");
            return result;
        }

        private static void DetectCycles(
            Dictionary<string, IndicatorNodeConfig> nodesById,
            IndicatorCombinationValidationResult result)
        {
            var states = new Dictionary<string, int>();
            foreach (KeyValuePair<string, IndicatorNodeConfig> pair in nodesById)
                Visit(pair.Value, nodesById, states, result);
        }

        private static void Visit(
            IndicatorNodeConfig node,
            Dictionary<string, IndicatorNodeConfig> nodesById,
            Dictionary<string, int> states,
            IndicatorCombinationValidationResult result)
        {
            if (states.TryGetValue(node.id, out int state))
            {
                if (state == 1)
                    result.AddError($"Attachment cycle detected at '{node.name}'.");
                return;
            }

            states[node.id] = 1;
            if (string.IsNullOrWhiteSpace(node.parentId) == false &&
                nodesById.TryGetValue(node.parentId, out IndicatorNodeConfig parent))
            {
                Visit(parent, nodesById, states, result);
            }
            states[node.id] = 2;
        }

        public string ToJson(bool prettyPrint = true)
        {
            Normalize();
            return JsonUtility.ToJson(this, prettyPrint);
        }

        public static IndicatorCombinationConfig FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("Combination JSON cannot be empty.", nameof(json));

            IndicatorCombinationConfig config;
            try
            {
                config = JsonUtility.FromJson<IndicatorCombinationConfig>(json);
            }
            catch (Exception exception)
            {
                throw new FormatException("The indicator combination JSON is invalid.", exception);
            }

            if (config == null)
                throw new FormatException("The indicator combination JSON produced no config.");
            config.Normalize();
            return config;
        }

        public static bool TryFromJson(
            string json,
            out IndicatorCombinationConfig config,
            out string error)
        {
            try
            {
                config = FromJson(json);
                IndicatorCombinationValidationResult validation = config.Validate();
                if (validation.IsValid == false)
                {
                    error = validation.GetMessage();
                    config = null;
                    return false;
                }

                error = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                config = null;
                error = exception.Message;
                return false;
            }
        }

        public IndicatorCombinationConfig Clone()
        {
            return FromJson(ToJson(false));
        }
    }

}

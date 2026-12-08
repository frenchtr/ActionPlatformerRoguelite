using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WalldoffStudios.AimIndicatorsV2
{
    public enum IndicatorType
    {
        // Keep the original numeric values stable for serialized scenes/assets.
        CONE = 0,
        LINE = 1,
        PARABOLIC = 2,
        TARGET = 3,
        // Built-in AnimationCurve spline; also retained as the category for
        // third-party IndicatorBase subclasses created through the generic factory.
        CUSTOM = 4,
        CURVED = 5,
        LINE_BOUNCE = 6,
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshRenderer), typeof(MeshFilter), typeof(IndicatorSettings))]
    public abstract partial class IndicatorBase : MonoBehaviour, IIndicator, IFillableIndicator,
        IIndicatorEndPointProvider
    {
        private const string DecalProjectorObjectName = "Aim Indicator Decal Projector";

        private sealed class RuntimeWarningState
        {
            public bool WarnedAboutMissingDecalFeature;
        }

        private static readonly DefaultIndicatorMaterialProvider FallbackMaterialProvider =
            new DefaultIndicatorMaterialProvider();
        private static readonly RuntimeWarningState WarningState =
            new RuntimeWarningState();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            WarningState.WarnedAboutMissingDecalFeature = false;
        }

        private Coroutine fillRoutine;
        private float currentFillAmount;
        private bool fillAmountInitialized;
        private bool dependenciesAssigned;
        private bool keywordsPrepared;
        private bool initialized;
        private bool renderBackendPrepared;
        private bool preparedDecalMode;
        private bool aimVisibilityRequested;
        private bool hasAimVisibilityRequest;
        private Mesh generatedMesh;
        private Material ownedDecalMaterial;
        private DecalProjector decalProjector;
        private bool decalProjectorPrepared;
        private readonly SurfacePathCollisionSolver surfacePathSolver =
            new SurfacePathCollisionSolver();

        [SerializeField, HideInInspector] private IndicatorSettings injectedSettings;
        [SerializeField, HideInInspector] private MeshRenderer injectedMeshRenderer;
        [SerializeField, HideInInspector] private MeshFilter injectedMeshFilter;

        protected IndicatorSettings settings => injectedSettings;
        protected MeshRenderer meshRenderer => injectedMeshRenderer;
        protected MeshFilter meshFilter => injectedMeshFilter;
        protected MaterialPropertyBlock matPropertyBlock { get; private set; }

        /// <summary>The last visibility requested through <see cref="ToggleAimRenderer"/>.</summary>
        protected bool AimVisibilityRequested => aimVisibilityRequested;

        /// <summary>
        /// Built-in material category used when no material was staged explicitly.
        /// Third-party CUSTOM subclasses intentionally receive no fallback; a built-in
        /// custom path can override this and reuse one of the package categories.
        /// </summary>
        protected virtual IndicatorType? DefaultMaterialType =>
            IndicatorType == IndicatorType.CUSTOM
                ? (IndicatorType?)null
                : IndicatorType;

        public IndicatorType IndicatorType { get; protected set; }
        public GameObject GameObject => gameObject;
        public Transform Transform => transform;

        /// <summary>
        /// Semantic end of this indicator. Path-based indicators override this when
        /// collisions or curves move the end away from the default range direction.
        /// </summary>
        public virtual Vector3 EndPointWorld
        {
            get
            {
                float distance = settings.Range;
                Vector3 localEnd = Is2D
                    ? Vector3.up * distance
                    : Vector3.forward * distance;
                return transform.TransformPoint(localEnd);
            }
        }

        /// <summary>
        /// Orientation used by an end-attached child. The default preserves this
        /// indicator's orientation; reflected and spline paths may return a tangent.
        /// </summary>
        public virtual Quaternion EndPointRotationWorld => transform.rotation;

        public IndicatorSettings Settings => injectedSettings;

        public bool Is2D { get; set; }
        public bool IsInitialized => initialized;

        /// <summary>True when this indicator renders through a URP DecalProjector.</summary>
        public bool UsesDecal
        {
            get => renderBackendPrepared ? preparedDecalMode : settings.UseDecal;
        }

        /// <summary>
        /// The generated projector, or null for mesh indicators. It is exposed for
        /// advanced URP settings; configure receiver filtering through
        /// <see cref="IndicatorOptions.DecalRenderingLayerMask"/> so additional
        /// pooled projectors inherit the same mask.
        /// </summary>
        public DecalProjector DecalProjector => decalProjector;

        public bool IsVisible
        {
            get => UsesDecal
                ? decalProjector.enabled
                : meshRenderer.enabled;
        }

        protected static readonly int MainTex = Shader.PropertyToID("_MainTex");
        protected static readonly int MainColor = Shader.PropertyToID("_MainColor");
        protected static readonly int FillColor = Shader.PropertyToID("_FillColor");
        protected static readonly int Fill = Shader.PropertyToID("_Fill");
        protected static readonly int Brightness = Shader.PropertyToID("_Brightness");

        protected virtual void Awake()
        {
            if (dependenciesAssigned == false) ComposeDependencies();
            SetIndicatorType();
        }

#if UNITY_EDITOR
        protected virtual void OnValidate()
        {
            if (dependenciesAssigned == false) ComposeDependencies();
            SetIndicatorType();
            settings.IndicatorType = IndicatorType;
        }
#endif

        protected virtual void Start()
        {
            if (initialized == false) Initialize();
        }

        protected virtual void OnDestroy()
        {
            if (fillRoutine != null) StopCoroutine(fillRoutine);
            DestroyGeneratedMesh();
            DestroyOwnedDecalMaterial();
        }

        /// <summary>
        /// Performs deterministic setup immediately. The factory calls this before it
        /// returns, while scene-authored indicators are initialized from Start.
        /// Calling it more than once is safe.
        /// </summary>
        public void Initialize()
        {
            if (initialized) return;
            if (dependenciesAssigned == false)
            {
                throw new InvalidOperationException(
                    $"{GetType().Name} '{name}' has not received its required dependencies.");
            }

            SetIndicatorType();
            settings.IndicatorType = IndicatorType;
            IndicatorDecalUtility.ValidateConfiguration(IndicatorType, settings.UseDecal, Is2D);
            CaptureInitialFillAmount();
            PrepareRenderBackend();
            PrepareKeywords();
            ApplyVisualProperties();

            initialized = true;
            try
            {
                OnInitialize();
                ValidateRenderBackendState();
            }
            catch
            {
                initialized = false;
                throw;
            }
        }

        /// <summary>Type-specific initialization hook for custom indicators.</summary>
        protected virtual void OnInitialize()
        {
        }

        protected virtual void SetKeyWords()
        {
        }

        protected abstract void SetIndicatorType();

        /// <summary>
        /// Kept as a virtual method for backwards compatibility. Implement
        /// <see cref="IAimDirectionIndicator"/> on custom indicators that use it.
        /// </summary>
        public virtual void UpdateAim(Vector2 aimDir)
        {
        }

        public abstract void ToggleAim(bool toggle);

        /// <summary>
        /// Returns the effective visibility for an aim request. Always-display is an
        /// override: callers can stop aiming without hiding a debugging indicator.
        /// </summary>
        protected bool ShouldDisplayIndicator(bool requestedVisibility)
        {
            return requestedVisibility || settings.AlwaysDisplayIndicator;
        }

        protected void ToggleAimRenderer(bool toggle)
        {
            aimVisibilityRequested = toggle;
            hasAimVisibilityRequest = true;
            ApplyAimRendererVisibility();
        }

        private void ApplyAimRendererVisibility()
        {
            bool visible = ShouldDisplayIndicator(aimVisibilityRequested);
            if (UsesDecal)
            {
                meshRenderer.enabled = false;
                if (visible && decalProjector.gameObject.activeSelf == false)
                    decalProjector.gameObject.SetActive(true);
                decalProjector.enabled = visible;
                if (visible == false && decalProjector.gameObject.activeSelf)
                    decalProjector.gameObject.SetActive(false);
            }
            else
            {
                if (decalProjector != null)
                {
                    decalProjector.enabled = false;
                    if (decalProjector.gameObject.activeSelf)
                        decalProjector.gameObject.SetActive(false);
                }
                meshRenderer.enabled = visible;
            }
        }

        public virtual void OnValuesUpdated()
        {
            if (initialized == false)
            {
                throw new InvalidOperationException(
                    $"{nameof(OnValuesUpdated)} requires an initialized indicator. " +
                    "Factories initialize before returning; scene indicators initialize " +
                    "from Start.");
            }

            if (renderBackendPrepared == false || preparedDecalMode != settings.UseDecal)
            {
                IndicatorDecalUtility.ValidateConfiguration(
                    IndicatorType,
                    settings.UseDecal,
                    Is2D);
                PrepareRenderBackend(null, true);
            }

            ApplyDecalProjectorSettings();
            ApplyVisualProperties();
            if (hasAimVisibilityRequest) ApplyAimRendererVisibility();
            ValidateRenderBackendState();
        }

        public void AnimateFillAmount()
        {
            if (Application.isPlaying == false || settings.UseFillEffect == false ||
                isActiveAndEnabled == false)
            {
                return;
            }

            if (fillRoutine != null) StopCoroutine(fillRoutine);
            fillRoutine = StartCoroutine(UpdateAimFill());
        }

        private IEnumerator UpdateAimFill()
        {
            float fillAmount = 0.0f;
            while (fillAmount < 1.0f)
            {
                fillAmount += Time.deltaTime * settings.FillSpeed;
                SetFillAmount(fillAmount);
                yield return null;
            }

            SetFillAmount(1.0f);
            fillRoutine = null;
        }

        private void ApplyVisualProperties()
        {
            // A null setting means "use the material's artwork", not "replace it
            // with white". This matters for custom decal materials and for existing
            // mesh indicators that are switched to the decal backend.
            if (settings.MainTex != null)
            {
                SetRenderTexture(MainTex, settings.MainTex);
            }

            SetColors(settings.MainColor, settings.FillColor);
            SetBrightness(settings.Brightness);
            if (fillAmountInitialized)
                SetRenderFloat(Fill, currentFillAmount);
        }

        private void CaptureInitialFillAmount()
        {
            if (fillAmountInitialized) return;

            Material source = meshRenderer.sharedMaterial;
            currentFillAmount = source != null && source.HasProperty(Fill)
                ? Mathf.Clamp01(source.GetFloat(Fill))
                : 0.0f;
            fillAmountInitialized = true;
        }

        public void SetRendererMaterial(Material material)
        {
            if (material == null) throw new ArgumentNullException(nameof(material));

            if (UsesDecal)
            {
                if (IndicatorDecalUtility.IsDecalMaterial(material) == false)
                {
                    throw new ArgumentException(
                        $"Material '{material.name}' is not a valid URP decal material.",
                        nameof(material));
                }

                AssignOwnedDecalMaterial(material);
                ApplyVisualProperties();
            }
            else
            {
                if (IndicatorDecalUtility.IsDecalMaterial(material))
                {
                    throw new ArgumentException(
                        $"Material '{material.name}' is a URP decal material and cannot " +
                        "be used by the mesh backend.", nameof(material));
                }
                meshRenderer.sharedMaterial = material;
                keywordsPrepared = false;
                PrepareKeywords();
            }
        }

        /// <summary>Backwards-compatible alias for <see cref="SetTexture"/>.</summary>
        public void SetMaterial(Texture2D tex2D)
        {
            SetTexture(tex2D);
        }

        public void SetTexture(Texture2D texture)
        {
            if (texture == null) throw new ArgumentNullException(nameof(texture));

            settings.MainTex = texture;
            SetRenderTexture(MainTex, texture);
        }

        public void SetColors(Color primary, Color fill)
        {
            SetRenderColor(MainColor, primary);
            SetRenderColor(FillColor, fill);
        }

        public void SetBrightness(float value)
        {
            SetRenderFloat(Brightness, Mathf.Max(0.0f, value));
        }

        public void SetFillAmount(float fillAmount)
        {
            currentFillAmount = Mathf.Clamp01(fillAmount);
            fillAmountInitialized = true;
            SetRenderFloat(Fill, currentFillAmount);
        }

        private static void DestroyRuntimeObject(UnityEngine.Object value)
        {
            if (value == null) return;
            if (Application.isPlaying)
                Destroy(value);
            else
                DestroyImmediate(value);
        }

        private void ComposeDependencies()
        {
            IndicatorSettings resolvedSettings = injectedSettings != null
                ? injectedSettings
                : RequiredReference.Component<IndicatorSettings>(this);
            MeshRenderer resolvedRenderer = injectedMeshRenderer != null
                ? injectedMeshRenderer
                : RequiredReference.Component<MeshRenderer>(this);
            MeshFilter resolvedFilter = injectedMeshFilter != null
                ? injectedMeshFilter
                : RequiredReference.Component<MeshFilter>(this);
            InjectDependencies(resolvedSettings, resolvedRenderer, resolvedFilter);
        }

        /// <summary>
        /// Injects the required same-GameObject components before initialization.
        /// Runtime factories call this once; scene-authored indicators are wired by
        /// <see cref="Awake"/> / editor validation through the same method.
        /// </summary>
        public void InjectDependencies(
            IndicatorSettings indicatorSettings,
            MeshRenderer renderer,
            MeshFilter filter)
        {
            if (indicatorSettings == null)
                throw new ArgumentNullException(nameof(indicatorSettings));
            if (renderer == null) throw new ArgumentNullException(nameof(renderer));
            if (filter == null) throw new ArgumentNullException(nameof(filter));
            if (indicatorSettings.gameObject != gameObject ||
                renderer.gameObject != gameObject || filter.gameObject != gameObject)
            {
                throw new ArgumentException(
                    "Indicator dependencies must belong to the indicator GameObject.");
            }

            if (dependenciesAssigned)
            {
                if (injectedSettings == indicatorSettings &&
                    injectedMeshRenderer == renderer && injectedMeshFilter == filter)
                {
                    return;
                }

                throw new InvalidOperationException(
                    $"Dependencies have already been assigned to {GetType().Name} '{name}'.");
            }

            injectedSettings = indicatorSettings;
            injectedMeshRenderer = renderer;
            injectedMeshFilter = filter;
            matPropertyBlock = new MaterialPropertyBlock();
            dependenciesAssigned = true;
        }

        private void PrepareKeywords()
        {
            if (UsesDecal || keywordsPrepared) return;

            if (meshRenderer.sharedMaterial == null)
            {
                if (DefaultMaterialType.HasValue)
                {
                    throw new MissingReferenceException(
                        $"{GetType().Name} '{name}' requires a mesh material, but its " +
                        "MeshRenderer material is unassigned or has been destroyed.");
                }
                return;
            }

            SetKeyWords();
            keywordsPrepared = true;
        }

        private void ValidateRenderBackendState()
        {
            if (renderBackendPrepared == false)
            {
                throw new InvalidOperationException(
                    $"{GetType().Name} '{name}' did not prepare a rendering backend " +
                    "during initialization.");
            }

            if (preparedDecalMode)
            {
                if (decalProjector == null)
                {
                    throw new InvalidOperationException(
                        $"{GetType().Name} '{name}' did not create its required DecalProjector.");
                }
                if (ownedDecalMaterial == null)
                {
                    throw new InvalidOperationException(
                        $"{GetType().Name} '{name}' did not create its required decal material.");
                }
                if (decalProjector.material != ownedDecalMaterial)
                {
                    throw new InvalidOperationException(
                        $"{GetType().Name} '{name}' no longer owns the material assigned " +
                        "to its DecalProjector. Change materials through " +
                        $"{nameof(SetRendererMaterial)} instead of editing the generated " +
                        "projector directly.");
                }
                return;
            }

            if (DefaultMaterialType.HasValue)
            {
                if (meshRenderer.sharedMaterial == null)
                {
                    throw new InvalidOperationException(
                        $"{GetType().Name} '{name}' did not receive its required mesh material.");
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine.Rendering.Universal;
#endif
using Object = UnityEngine.Object;

namespace WalldoffStudios.AimIndicatorsV2
{
    [Serializable]
    public struct IndicatorInfo
    {
        public IndicatorType type;
        public IndicatorBase indicator;
        public IndicatorSettings settings;
        [HideInInspector] public int textureIndex;
    }

    /// <summary>
    /// Optional collection for batch operations. Indicators can be created and used
    /// without this component, and registered indicators do not have to be its children.
    /// </summary>
    public class IndicatorController : MonoBehaviour, IIndicatorCollection
    {
        [SerializeField] private List<IndicatorInfo> indicatorInfos = new List<IndicatorInfo>();
        [SerializeField] private IndicatorVisualsSO indicatorVisuals;

        private bool indicatorsInitialized;

        public IEnumerable<IIndicator> Indicators
        {
            get
            {
                for (int i = 0; i < indicatorInfos.Count; i++)
                    yield return indicatorInfos[i].indicator;
            }
        }

        private void OnEnable()
        {
            CollectChildIndicators();
        }

        private void Start()
        {
            InitializeIndicators();
        }

        private void InitializeIndicators()
        {
            if (indicatorsInitialized) return;

            // Inactive GameObjects and disabled components do not receive Start,
            // but they still participate in this controller's batch operations.
            // Wait until Start (or the first operation) so Awake can stage Is2D.
            CollectChildIndicators();
            for (int i = 0; i < indicatorInfos.Count; i++)
            {
                IndicatorInfo info = indicatorInfos[i];
                info.indicator.Initialize();
                info.type = info.indicator.IndicatorType;
                indicatorInfos[i] = info;
            }
            indicatorsInitialized = true;
        }

        private static void ComposeIndicatorDependencies(IndicatorBase indicator)
        {
            // Inactive descendants may not have received Awake either. Use the
            // same explicit, idempotent injection path as the runtime factory.
            indicator.InjectDependencies(
                indicator.GetComponent<IndicatorSettings>(),
                indicator.GetComponent<MeshRenderer>(),
                indicator.GetComponent<MeshFilter>());
        }

        /// <summary>
        /// Adds missing descendant indicators without discarding explicitly registered
        /// indicators elsewhere in the hierarchy.
        /// </summary>
        public void CollectChildIndicators()
        {
#if UNITY_EDITOR
            if (Application.isPlaying == false) ChildTransformDeleted();
#endif
            if (indicatorInfos == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(IndicatorController)} '{name}' was not given an indicator list.");
            }

            for (int i = 0; i < indicatorInfos.Count; i++)
            {
                IndicatorInfo info = indicatorInfos[i];
                if (info.indicator == null)
                {
                    throw new MissingReferenceException(
                        $"Registered indicator {i} on {nameof(IndicatorController)} " +
                        $"'{name}' was destroyed without first being unregistered.");
                }

                ComposeIndicatorDependencies(info.indicator);
                info.settings = info.indicator.Settings;
                if (info.settings == null)
                {
                    throw new InvalidOperationException(
                        $"Registered indicator '{info.indicator.name}' has not received " +
                        $"its required {nameof(IndicatorSettings)} dependency.");
                }
                info.type = info.settings.IndicatorType;
                indicatorInfos[i] = info;
            }

            IndicatorBase[] descendants = GetComponentsInChildren<IndicatorBase>(true);
            for (int i = 0; i < descendants.Length; i++)
            {
                RegisterIndicator(descendants[i]);
            }
        }

        public bool RegisterIndicator(IIndicator indicator)
        {
            if (indicator == null) throw new ArgumentNullException(nameof(indicator));
            if (!(indicator is IndicatorBase indicatorComponent))
            {
                throw new ArgumentException(
                    $"{nameof(IndicatorController)} can only serialize indicators derived " +
                    $"from {nameof(IndicatorBase)}.",
                    nameof(indicator));
            }
            if (indicatorComponent == null)
            {
                throw new MissingReferenceException(
                    "A destroyed indicator cannot be registered.");
            }
            if (indicatorInfos == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(IndicatorController)} '{name}' was not set up correctly.");
            }
            for (int i = 0; i < indicatorInfos.Count; i++)
            {
                if (indicatorInfos[i].indicator == indicatorComponent) return false;
            }

            ComposeIndicatorDependencies(indicatorComponent);
            if (indicatorsInitialized) indicatorComponent.Initialize();

            IndicatorSettings indicatorSettings = indicatorComponent.Settings;
            if (indicatorSettings == null)
            {
                throw new InvalidOperationException(
                    $"Indicator '{indicatorComponent.name}' has not received its required " +
                    $"{nameof(IndicatorSettings)} dependency.");
            }
            indicatorInfos.Add(new IndicatorInfo
            {
                type = indicatorSettings.IndicatorType,
                indicator = indicatorComponent,
                settings = indicatorSettings,
                textureIndex = 0,
            });
            return true;
        }

        public bool UnregisterIndicator(IIndicator indicator)
        {
            if (indicator == null) throw new ArgumentNullException(nameof(indicator));

            IndicatorBase indicatorComponent = indicator as IndicatorBase;
            for (int i = 0; i < indicatorInfos.Count; i++)
            {
                bool isSameReference = ReferenceEquals(indicatorInfos[i].indicator, indicator);
                bool isSameComponent = indicatorComponent != null &&
                                       indicatorInfos[i].indicator == indicatorComponent;
                if (isSameReference == false && isSameComponent == false) continue;

                indicatorInfos.RemoveAt(i);
                return true;
            }

            return false;
        }

        /// <summary>Creates and registers an indicator under this transform.</summary>
        public IndicatorBase CreateIndicator(
            IndicatorType type,
            IndicatorOptions options = default)
        {
            return CreateIndicator(transform, type, options);
        }

        /// <summary>
        /// Creates and registers an indicator under any requested parent. The parent
        /// does not need an IndicatorController.
        /// </summary>
        public IndicatorBase CreateIndicator(
            Transform parent,
            IndicatorType type,
            IndicatorOptions options = default)
        {
            IIndicator created = IndicatorFactory.CreateIndicator(parent, type, options);
            IndicatorBase indicator = created as IndicatorBase;
            if (indicator == null)
            {
                throw new InvalidOperationException(
                    "IndicatorController requires factory results derived from IndicatorBase.");
            }

            RegisterIndicator(indicator);
            ApplyVisualDefaults(indicator);
            return indicator;
        }

        /// <summary>
        /// Creates a complete combination under this controller and registers every
        /// result for the controller's existing batch operations.
        /// </summary>
        public IndicatorCombinationInstance CreateCombination(
            IndicatorCombinationConfig configuration,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            IndicatorCombinationInstance combination =
                IndicatorFactory.CreateCombination(transform, configuration, resolver);
            RegisterCombinationIndicators(combination);
            return combination;
        }

        public IndicatorCombinationInstance CreateCombination(
            IndicatorCombinationAsset asset,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            IndicatorCombinationInstance combination =
                IndicatorFactory.CreateCombination(transform, asset, resolver);
            RegisterCombinationIndicators(combination);
            return combination;
        }

        public IndicatorCombinationInstance CreateCombinationFromJson(
            string json,
            IIndicatorCombinationAssetResolver resolver = null)
        {
            IndicatorCombinationInstance combination =
                IndicatorFactory.CreateCombinationFromJson(transform, json, resolver);
            RegisterCombinationIndicators(combination);
            return combination;
        }

        private void RegisterCombinationIndicators(
            IndicatorCombinationInstance combination)
        {
            foreach (IIndicator indicator in combination.Indicators)
                RegisterIndicator(indicator);
        }

        private void ApplyVisualDefaults(IndicatorBase indicator)
        {
            if (indicatorVisuals == null ||
                indicator.IndicatorType == IndicatorType.CUSTOM)
            {
                return;
            }

            IndicatorSettings indicatorSettings = indicator.Settings;
            Tuple<Texture2D, int> textureAndIndex = indicatorVisuals.GetTextureAndIndex(
                indicatorSettings.IndicatorType,
                0,
                true);

            if (indicatorSettings.MainTex == null && textureAndIndex != null)
            {
                indicatorSettings.MainTex = textureAndIndex.Item1;
                indicator.SetTexture(textureAndIndex.Item1);
            }
        }

#if UNITY_EDITOR
        private static readonly DefaultIndicatorMaterialProvider ReplacementMaterialProvider =
            new DefaultIndicatorMaterialProvider();

        private Material[] indicatorMats;

        public void SetMaterialReferences(Material[] mats) => indicatorMats = mats;

        public void SetCorrectIndicatorType()
        {
            if (Application.isPlaying == false)
            {
                // Commit the enum property's pending diff before replacing the
                // referenced component. A diff spanning destruction can retain a
                // stale native reference when Undo recreates the old component.
                Undo.FlushUndoRecordObjects();
                Undo.RegisterCompleteObjectUndo(this, "Change Indicator Type");
            }
            for (int i = 0; i < indicatorInfos.Count; i++)
            {
                IndicatorInfo info = indicatorInfos[i];
                if (info.indicator == null)
                {
                    throw new MissingReferenceException(
                        $"Indicator at index {i} was destroyed directly. Use the " +
                        $"{nameof(IndicatorController)} Remove action so it can unregister " +
                        "the indicator before destroying it.");
                }

                GameObject currentIndicatorObject = info.indicator.gameObject;
                switch (info.type)
                {
                    case IndicatorType.CONE:
                        ReplaceIndicatorComponent<ConeIndicator>(
                            ref info,
                            currentIndicatorObject,
                            "Cone Indicator",
                            0);
                        break;
                    case IndicatorType.LINE:
                        ReplaceIndicatorComponent<LineIndicator>(
                            ref info,
                            currentIndicatorObject,
                            "Line Indicator",
                            1);
                        break;
                    case IndicatorType.LINE_BOUNCE:
                        ReplaceIndicatorComponent<LineBounceIndicator>(
                            ref info,
                            currentIndicatorObject,
                            "Line Bounce Indicator",
                            1);
                        break;
                    case IndicatorType.PARABOLIC:
                        ReplaceIndicatorComponent<ParabolicIndicator>(
                            ref info,
                            currentIndicatorObject,
                            "Parabolic Indicator",
                            2);
                        break;
                    case IndicatorType.TARGET:
                        ReplaceIndicatorComponent<TargetIndicator>(
                            ref info,
                            currentIndicatorObject,
                            "Target Indicator",
                            3);
                        break;
                    case IndicatorType.CURVED:
                        ReplaceIndicatorComponent<CurvedIndicator>(
                            ref info,
                            currentIndicatorObject,
                            "Curved Indicator",
                            4);
                        break;
                    case IndicatorType.CUSTOM:
                        IndicatorType componentType = GetComponentIndicatorType(info.indicator);
                        if (info.indicator is CustomIndicator)
                        {
                            info.settings = currentIndicatorObject
                                .GetComponent<IndicatorSettings>();
                            info.settings.IndicatorType = IndicatorType.CUSTOM;
                        }
                        else if (componentType == IndicatorType.CUSTOM)
                        {
                            // Preserve third-party custom subclasses already registered
                            // with the controller rather than replacing user code.
                            info.settings.IndicatorType = IndicatorType.CUSTOM;
                        }
                        else
                        {
                            ReplaceIndicatorComponent<CustomIndicator>(
                                ref info,
                                currentIndicatorObject,
                                "Custom Spline Indicator",
                                1);
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(info.type), info.type, null);
                }

                if (Application.isPlaying == false)
                    Undo.RecordObject(this, "Change Indicator Type");
                indicatorInfos[i] = info;
                if (info.indicator.transform.parent == transform)
                    info.indicator.transform.SetSiblingIndex(i);
            }
            if (Application.isPlaying == false) Undo.FlushUndoRecordObjects();
        }

        private static IndicatorType GetComponentIndicatorType(IndicatorBase indicator)
        {
            if (indicator is ConeIndicator) return IndicatorType.CONE;
            if (indicator is LineBounceIndicator) return IndicatorType.LINE_BOUNCE;
            if (indicator is LineIndicator) return IndicatorType.LINE;
            if (indicator is ParabolicIndicator) return IndicatorType.PARABOLIC;
            if (indicator is TargetIndicator) return IndicatorType.TARGET;
            if (indicator is CurvedIndicator) return IndicatorType.CURVED;
            if (indicator is CustomIndicator) return IndicatorType.CUSTOM;
            return IndicatorType.CUSTOM;
        }

        private void ReplaceIndicatorComponent<TIndicator>(
            ref IndicatorInfo info,
            GameObject indicatorObject,
            string objectName,
            int materialIndex)
            where TIndicator : IndicatorBase
        {
            if (info.indicator is TIndicator)
            {
                info.settings = indicatorObject.GetComponent<IndicatorSettings>();
                info.indicator.InjectDependencies(
                    info.settings,
                    indicatorObject.GetComponent<MeshRenderer>(),
                    indicatorObject.GetComponent<MeshFilter>());
                info.settings.IndicatorType = info.type;
                return;
            }

            bool is2D = info.indicator.Is2D;
            bool wasVisible = info.indicator.IsInitialized
                ? info.indicator.IsVisible : info.settings.AlwaysDisplayIndicator;

            if (Application.isPlaying == false)
            {
                Undo.RegisterFullObjectHierarchyUndo(indicatorObject, "Change Indicator Type");
                Undo.DestroyObjectImmediate(info.indicator);
            }
            else
                DestroyImmediate(info.indicator);
            indicatorObject.name = objectName;
            info.indicator = Application.isPlaying
                ? indicatorObject.AddComponent<TIndicator>()
                : Undo.AddComponent<TIndicator>(indicatorObject);
            info.settings = indicatorObject.GetComponent<IndicatorSettings>();
            MeshRenderer renderer = indicatorObject.GetComponent<MeshRenderer>();
            MeshFilter filter = indicatorObject.GetComponent<MeshFilter>();
            info.indicator.InjectDependencies(info.settings, renderer, filter);
            info.indicator.Is2D = is2D;
            info.settings.IndicatorType = info.type;
            if (info.type == IndicatorType.PARABOLIC && info.settings.EndPointTarget == null)
            {
                info.settings.CreateDefaultEndPointTarget();
                if (Application.isPlaying == false)
                    Undo.RegisterCreatedObjectUndo(info.settings.EndPointTarget.gameObject,
                        "Create Indicator Endpoint");
            }
            ApplyInspectorCreationDefaults(info.type, info.settings);
            if (is2D) info.settings.UseDecal = false;

            if (info.settings.UseDecal == false)
            {
                DisableDecalProjectors(indicatorObject);
            }

            renderer.sharedMaterial = GetReplacementMaterial(
                info.type,
                materialIndex,
                info.settings.UseDecal);

            SetCorrectTextures(ref info);

            // Components added while the game is running have already missed the
            // controller's startup pass. Initialize immediately so the dropdown is
            // useful for live indicator testing rather than only changing metadata.
            if (Application.isPlaying)
            {
                info.indicator.Initialize();
                info.indicator.ToggleAim(wasVisible);
            }
        }

        private static void ApplyInspectorCreationDefaults(
            IndicatorType type,
            IndicatorSettings settings)
        {
            if (type != IndicatorType.LINE_BOUNCE) return;

            settings.UseDecal = true;
            settings.DecalRenderingLayerMask =
                RenderingLayerMask.defaultRenderingLayerMask;
            settings.DecalProjectionDepth = 6.0f;
            settings.DecalDrawDistance = 100.0f;
            settings.DecalFadeStart = 0.9f;
            settings.DecalAngleFadeStart = 35.0f;
            settings.DecalAngleFadeEnd = 45.0f;
            settings.AlwaysDisplayIndicator = true;
            settings.Range = 40.0f;
            settings.MeshWidth = 1.51f;
            settings.EdgePadding = 0.5f;
            settings.MaxBounces = 2;
            settings.Raycasts = 26;
            settings.TimeBetweenRaycasts = 0.0f;
            settings.MinDistanceForUpdate = 0.001f;
            settings.ObstacleMask = LayerMask.GetMask("Obstacles");
            settings.UseHitDetection = true;
            settings.FollowSurface = false;
            settings.DrawDebug = true;
            settings.LerpTime = 0.1f;
        }

        private static void DisableDecalProjectors(GameObject indicatorObject)
        {
            DecalProjector[] projectors =
                indicatorObject.GetComponentsInChildren<DecalProjector>(true);
            for (int i = 0; i < projectors.Length; i++)
            {
                if (projectors[i].transform.parent != indicatorObject.transform) continue;
                projectors[i].enabled = false;
                projectors[i].material = null;
                if (projectors[i].gameObject.activeSelf)
                    projectors[i].gameObject.SetActive(false);
            }
        }

        private Material GetReplacementMaterial(
            IndicatorType type,
            int materialIndex,
            bool useDecal)
        {
            IndicatorType materialType = type == IndicatorType.CUSTOM
                ? IndicatorType.LINE
                : type;
            if (useDecal)
            {
                return ReplacementMaterialProvider.GetDecalMaterial(materialType);
            }

            if (indicatorMats != null &&
                materialIndex >= 0 &&
                materialIndex < indicatorMats.Length &&
                indicatorMats[materialIndex] != null)
            {
                return indicatorMats[materialIndex];
            }

            return ReplacementMaterialProvider.GetMaterial(materialType);
        }

        private void SetCorrectTextures(ref IndicatorInfo info)
        {
            if (indicatorVisuals == null) return;

            Tuple<Texture2D, int> textureAndIndex =
                indicatorVisuals.GetTextureAndIndex(info.type, 0, true);
            if (textureAndIndex != null)
            {
                info.settings.MainTex = textureAndIndex.Item1;
                info.textureIndex = textureAndIndex.Item2;
            }
        }

        public IndicatorType GetCurrentType(int index)
        {
            if (index < 0 || index >= indicatorInfos.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            return indicatorInfos[index].type;
        }

        public void ChildTransformDeleted()
        {
            if (indicatorInfos == null) return;
            if (Application.isPlaying == false)
            {
                // Hierarchy deletion and Undo are normal authoring operations.
                // Keep the strict ownership checks for runtime API misuse.
                if (indicatorInfos.Exists(info => info.indicator == null))
                {
                    Undo.RecordObject(this, "Remove Deleted Indicator References");
                    indicatorInfos.RemoveAll(info => info.indicator == null);
                    EditorUtility.SetDirty(this);
                }
                return;
            }
            for (int i = 0; i < indicatorInfos.Count; i++)
            {
                if (indicatorInfos[i].indicator == null)
                {
                    throw new MissingReferenceException(
                        $"Indicator at index {i} was destroyed without being removed " +
                        $"through {nameof(IndicatorController)}.");
                }
            }
        }

        public void AddIndicator()
        {
            Material material = indicatorMats != null && indicatorMats.Length > 0
                ? indicatorMats[0]
                : null;
            IndicatorBase created = (IndicatorBase)IndicatorFactory.CreateIndicator(transform,
                IndicatorType.CONE,
                new IndicatorOptions { Material = material });
            if (Application.isPlaying == false)
            {
                Undo.RegisterCreatedObjectUndo(created.gameObject, "Add Indicator");
                Undo.RecordObject(this, "Add Indicator");
            }
            RegisterIndicator(created);
            ApplyVisualDefaults(created);
        }

        public void DuplicateIndicator(int index)
        {
            if (index < 0 || index >= indicatorInfos.Count)
                throw new ArgumentOutOfRangeException(nameof(index));

            IndicatorInfo source = indicatorInfos[index];
            Transform sourceParent = source.indicator.transform.parent;
            GameObject duplicate = Instantiate(source.indicator.gameObject, sourceParent);
            duplicate.name = source.indicator.gameObject.name;
            if (Application.isPlaying == false)
            {
                Undo.RegisterCreatedObjectUndo(duplicate, "Duplicate Indicator");
                Undo.RecordObject(this, "Duplicate Indicator");
            }
            RegisterIndicator(duplicate.GetComponent<IndicatorBase>());
        }

        public void RemoveIndicator(int index)
        {
            if (index < 0 || index >= indicatorInfos.Count)
                throw new ArgumentOutOfRangeException(nameof(index));

            IndicatorBase indicator = indicatorInfos[index].indicator;
            if (Application.isPlaying == false)
                Undo.RegisterCompleteObjectUndo(this, "Remove Indicator");
            indicatorInfos.RemoveAt(index);
            if (indicator != null)
            {
                if (Application.isPlaying) Destroy(indicator.gameObject);
                else Undo.DestroyObjectImmediate(indicator.gameObject);
            }
        }
#endif

        public void RemoveAllIndicators()
        {
#if UNITY_EDITOR
            if (Application.isPlaying == false)
                Undo.RegisterCompleteObjectUndo(this, "Remove All Indicators");
#endif
            var indicators = new List<IndicatorBase>();
            for (int i = 0; i < indicatorInfos.Count; i++)
            {
                if (indicatorInfos[i].indicator != null)
                    indicators.Add(indicatorInfos[i].indicator);
            }

            indicatorInfos.Clear();
            for (int i = 0; i < indicators.Count; i++)
            {
                if (Application.isPlaying)
                    Object.Destroy(indicators[i].gameObject);
                else
#if UNITY_EDITOR
                    Undo.DestroyObjectImmediate(indicators[i].gameObject);
#else
                    Object.DestroyImmediate(indicators[i].gameObject);
#endif
            }
        }

        public void SetWorldSpace(bool is2D)
        {
            foreach (IIndicator indicator in Indicators)
            {
                if (indicator.IsInitialized)
                {
                    indicator.ApplyOptions(new IndicatorOptions { Is2D = is2D });
                }
                else
                {
                    indicator.Is2D = is2D;
                }
            }
        }

        public void ShotIndicator()
        {
            InitializeIndicators();
            foreach (IIndicator indicator in Indicators)
            {
                if (indicator.GameObject.activeInHierarchy == false) continue;
                if (indicator is IFillableIndicator fillable) fillable.AnimateFillAmount();
            }
        }

        public void SetIndicatorFillAmount(float value)
        {
            InitializeIndicators();
            foreach (IIndicator indicator in Indicators)
            {
                if (indicator.GameObject.activeInHierarchy == false) continue;
                if (indicator is IFillableIndicator fillable) fillable.SetFillAmount(value);
            }
        }

        public void UpdateIndicatorAim(Vector2 aimDir)
        {
            InitializeIndicators();
            foreach (IIndicator indicator in Indicators)
            {
                if (indicator is IAimDirectionIndicator aimIndicator)
                    aimIndicator.UpdateAim(aimDir);
            }
        }

        public void SetConeFOV(float fov)
        {
            InitializeIndicators();
            foreach (IIndicator indicator in Indicators)
            {
                if (indicator is IFieldOfViewIndicator fovIndicator)
                    fovIndicator.SetFOV(fov);
            }
        }

        public void ToggleAim(bool toggle)
        {
            InitializeIndicators();
            foreach (IIndicator indicator in Indicators)
            {
                indicator.ToggleAim(toggle);
            }
        }

        public void IndicatorResetFillAmount()
        {
            InitializeIndicators();
            foreach (IIndicator indicator in Indicators)
            {
                if (indicator.Settings.UseFillEffect == false) continue;
                if (indicator is IFillableIndicator fillable) fillable.SetFillAmount(0.0f);
            }
        }

        public void IndicatorToggleTexture(bool next)
        {
            if (indicatorVisuals == null)
            {
                Debug.LogWarning("No IndicatorVisualsSO is assigned.", this);
                return;
            }

            InitializeIndicators();
            for (int i = 0; i < indicatorInfos.Count; i++)
            {
                IndicatorInfo info = indicatorInfos[i];
                if (info.type == IndicatorType.CUSTOM) continue;

                info.textureIndex += next ? 1 : -1;
                Tuple<Texture2D, int> textureAndIndex =
                    indicatorVisuals.GetTextureAndIndex(info.type, info.textureIndex, next);

                if (textureAndIndex == null || textureAndIndex.Item1 == null)
                {
                    throw new InvalidOperationException(
                        $"The texture array for {info.type} is empty. " +
                        "Assign at least one texture to the IndicatorVisualsSO.");
                }

                info.settings.MainTex = textureAndIndex.Item1;
                info.indicator.SetTexture(textureAndIndex.Item1);
                info.textureIndex = textureAndIndex.Item2;
                indicatorInfos[i] = info;
            }
        }
    }
}

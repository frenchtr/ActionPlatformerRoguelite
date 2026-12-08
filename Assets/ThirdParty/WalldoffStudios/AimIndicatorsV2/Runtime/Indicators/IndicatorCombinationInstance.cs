using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Runtime handle for a spawned combination. It provides no-code-friendly batch
    /// methods and id-based access while remaining an optional collection just like
    /// <see cref="IndicatorController"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IndicatorCombinationInstance : MonoBehaviour, IIndicatorCollection
    {
        [SerializeField] private string combinationName = "Indicator Combination";
        [SerializeField] private List<string> indicatorIds = new List<string>();
        [SerializeField] private List<IndicatorBase> indicatorComponents =
            new List<IndicatorBase>();
        [SerializeField] private List<IndicatorEndPointAnchor> endPointAnchors =
            new List<IndicatorEndPointAnchor>();

        private readonly Dictionary<string, IndicatorBase> indicatorsById =
            new Dictionary<string, IndicatorBase>();
        private readonly List<Object> ownedRuntimeAssets = new List<Object>();

        public string CombinationName => combinationName;
        public int Count => indicatorComponents.Count;

        public IEnumerable<IIndicator> Indicators
        {
            get
            {
                for (int i = 0; i < indicatorComponents.Count; i++)
                    yield return indicatorComponents[i];
            }
        }

        private void Awake()
        {
            RebuildLookup();
        }

        private void OnEnable()
        {
            RebuildLookup();
            RefreshAttachments();
        }

        private void LateUpdate()
        {
            RefreshAttachments();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < ownedRuntimeAssets.Count; i++)
            {
                Object asset = ownedRuntimeAssets[i];
                if (asset == null) continue;
                if (Application.isPlaying)
                    Destroy(asset);
                else
                    DestroyImmediate(asset);
            }
            ownedRuntimeAssets.Clear();
        }

        internal void InitializeRuntime(string displayName)
        {
            combinationName = string.IsNullOrWhiteSpace(displayName)
                ? "Indicator Combination"
                : displayName;
            indicatorIds = new List<string>();
            indicatorComponents = new List<IndicatorBase>();
            endPointAnchors = new List<IndicatorEndPointAnchor>();
            indicatorsById.Clear();
        }

        internal void AddSpawnedIndicator(string id, IndicatorBase indicator)
        {
            if (indicator == null) throw new ArgumentNullException(nameof(indicator));
            if (string.IsNullOrWhiteSpace(id)) id = Guid.NewGuid().ToString("N");
            if (indicatorsById.ContainsKey(id))
                throw new ArgumentException($"An indicator with id '{id}' already exists.", nameof(id));

            indicatorIds.Add(id);
            indicatorComponents.Add(indicator);
            indicatorsById.Add(id, indicator);
        }

        internal void AddEndPointAnchor(IndicatorEndPointAnchor anchor)
        {
            if (anchor == null) throw new ArgumentNullException(nameof(anchor));
            if (endPointAnchors.Contains(anchor) == false)
                endPointAnchors.Add(anchor);
        }

        internal void AddOwnedRuntimeAsset(Object asset)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            if (ownedRuntimeAssets.Contains(asset) == false)
                ownedRuntimeAssets.Add(asset);
        }

        public bool TryGetIndicator(string id, out IIndicator indicator)
        {
            EnsureLookup();
            if (string.IsNullOrWhiteSpace(id) == false &&
                indicatorsById.TryGetValue(id, out IndicatorBase component))
            {
                if (component == null)
                {
                    throw new MissingReferenceException(
                        $"Indicator '{id}' in combination '{combinationName}' was " +
                        "destroyed without first being unregistered.");
                }
                indicator = component;
                return true;
            }

            indicator = null;
            return false;
        }

        public IIndicator GetIndicator(string id)
        {
            if (TryGetIndicator(id, out IIndicator indicator)) return indicator;
            throw new KeyNotFoundException(
                $"Combination '{combinationName}' has no indicator with id '{id}'.");
        }

        public TIndicator GetIndicator<TIndicator>(string id)
            where TIndicator : IndicatorBase
        {
            IIndicator indicator = GetIndicator(id);
            if (indicator is TIndicator typed) return typed;
            throw new InvalidCastException(
                $"Indicator '{id}' is {indicator.GetType().Name}, not {typeof(TIndicator).Name}.");
        }

        public bool RegisterIndicator(IIndicator indicator)
        {
            if (indicator == null) throw new ArgumentNullException(nameof(indicator));
            if (!(indicator is IndicatorBase component))
            {
                throw new ArgumentException(
                    $"Registered indicators must derive from {nameof(IndicatorBase)}.",
                    nameof(indicator));
            }
            if (component == null)
                throw new MissingReferenceException("A destroyed indicator cannot be registered.");
            if (indicatorComponents.Contains(component)) return false;

            AddSpawnedIndicator(Guid.NewGuid().ToString("N"), component);
            return true;
        }

        public bool UnregisterIndicator(IIndicator indicator)
        {
            if (indicator == null) throw new ArgumentNullException(nameof(indicator));
            if (!(indicator is IndicatorBase component)) return false;

            int index = indicatorComponents.IndexOf(component);
            if (index < 0) return false;
            string id = index < indicatorIds.Count ? indicatorIds[index] : string.Empty;
            indicatorComponents.RemoveAt(index);
            if (index < indicatorIds.Count) indicatorIds.RemoveAt(index);
            if (string.IsNullOrWhiteSpace(id) == false) indicatorsById.Remove(id);
            return true;
        }

        /// <summary>Shows or hides every indicator in one call.</summary>
        public void ToggleAim(bool visible)
        {
            ForEach(indicator => indicator.ToggleAim(visible));
        }

        public void Show() => ToggleAim(true);
        public void Hide() => ToggleAim(false);

        /// <summary>Drives every aim-direction-capable indicator, such as trajectories.</summary>
        public void UpdateAim(Vector2 aimDirection)
        {
            RefreshAttachments();

            // Indicators are registered parent-first. Refresh after each trajectory
            // update so a child trajectory solves from its parent's new endpoint in
            // the same call, including ground-aware multi-stage chains.
            for (int i = 0; i < indicatorComponents.Count; i++)
            {
                IndicatorBase indicator = indicatorComponents[i];
                if (indicator is IAimDirectionIndicator aimIndicator)
                {
                    aimIndicator.UpdateAim(aimDirection);
                    RefreshAttachments();
                }
            }
        }

        public void SetFillAmount(float value)
        {
            ForEach(indicator =>
            {
                if (indicator is IFillableIndicator fillable)
                    fillable.SetFillAmount(value);
            });
        }

        public void AnimateFill()
        {
            ForEach(indicator =>
            {
                if (indicator is IFillableIndicator fillable)
                    fillable.AnimateFillAmount();
            });
        }

        /// <summary>Backwards-friendly alias matching IndicatorController.</summary>
        public void ShotIndicator() => AnimateFill();

        public void SetIndicatorActive(string id, bool active)
        {
            IIndicator indicator = GetIndicator(id);
            indicator.GameObject.SetActive(active);
            RefreshAttachments();
        }

        public void RefreshAttachments()
        {
            // Anchors are added in topological parent-to-child order. Refreshing in
            // that same order lets deep chains settle completely in one frame.
            for (int i = 0; i < endPointAnchors.Count; i++)
                endPointAnchors[i].RefreshNow();
        }

        /// <summary>Destroys this complete spawned combination.</summary>
        public void Despawn()
        {
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }

        private void ForEach(Action<IndicatorBase> action)
        {
            for (int i = 0; i < indicatorComponents.Count; i++)
                action(indicatorComponents[i]);
        }

        private void EnsureLookup()
        {
            if (indicatorsById.Count != indicatorComponents.Count)
                RebuildLookup();
        }

        private void RebuildLookup()
        {
            if (indicatorIds == null || indicatorComponents == null ||
                endPointAnchors == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(IndicatorCombinationInstance)} '{name}' has incomplete " +
                    "serialized dependencies.");
            }
            if (indicatorIds.Count != indicatorComponents.Count)
            {
                throw new InvalidOperationException(
                    $"Combination '{combinationName}' has {indicatorIds.Count} ids but " +
                    $"{indicatorComponents.Count} indicator components.");
            }

            indicatorsById.Clear();
            for (int i = 0; i < indicatorComponents.Count; i++)
            {
                string id = indicatorIds[i];
                if (string.IsNullOrWhiteSpace(id))
                {
                    throw new InvalidOperationException(
                        $"Indicator {i} in combination '{combinationName}' has no id.");
                }
                if (indicatorComponents[i] == null)
                {
                    throw new MissingReferenceException(
                        $"Indicator '{id}' in combination '{combinationName}' was destroyed " +
                        "without first being unregistered.");
                }
                if (indicatorsById.ContainsKey(id))
                {
                    throw new InvalidOperationException(
                        $"Combination '{combinationName}' contains duplicate id '{id}'.");
                }
                indicatorsById.Add(id, indicatorComponents[i]);
            }

            for (int i = 0; i < endPointAnchors.Count; i++)
            {
                if (endPointAnchors[i] == null)
                {
                    throw new MissingReferenceException(
                        $"Endpoint anchor {i} in combination '{combinationName}' was " +
                        "destroyed independently.");
                }
            }
        }
    }

}

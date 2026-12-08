using System;
using UnityEngine;
using UnityEngine.Events;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// No-code component for spawning a combination from a drag-and-drop asset or an
    /// exported JSON/TXT TextAsset. Its public methods can be connected directly to
    /// buttons, animation events, timelines, triggers, and other UnityEvents.
    /// </summary>
    [AddComponentMenu("Walldoff Studios/Aim Indicators V2/Indicator Combination Spawner")]
    [DisallowMultipleComponent]
    public sealed class IndicatorCombinationSpawner : MonoBehaviour
    {
        [Header("Drag in one config source")]
        [SerializeField] private IndicatorCombinationAsset combinationAsset;
        [SerializeField] private TextAsset jsonOrTextConfig;

        [Header("Spawn")]
        [Tooltip("Defaults to this GameObject when left empty.")]
        [SerializeField] private Transform spawnParent;
        [SerializeField] private bool spawnOnStart = true;
        [SerializeField] private bool replaceExisting = true;
        [SerializeField] private bool showAllAfterSpawn;
        [SerializeField] private bool despawnOnDisable;

        [Header("Events")]
        [SerializeField] private UnityEvent onSpawned = new UnityEvent();
        [SerializeField] private UnityEvent onDespawned = new UnityEvent();

        [SerializeField, HideInInspector]
        private IndicatorCombinationInstance instance;

        public IndicatorCombinationAsset CombinationAsset
        {
            get => combinationAsset;
            set => combinationAsset = value;
        }

        public TextAsset JsonOrTextConfig
        {
            get => jsonOrTextConfig;
            set => jsonOrTextConfig = value;
        }

        public IndicatorCombinationInstance Instance => instance;
        public bool IsSpawned => instance != null;

        private void Start()
        {
            if (spawnOnStart) Spawn();
        }

        private void OnDisable()
        {
            if (despawnOnDisable && instance != null) Despawn();
        }

        /// <summary>Spawns whichever config source is assigned in the Inspector.</summary>
        public void Spawn()
        {
            if (instance != null)
            {
                if (replaceExisting)
                    Despawn();
                else
                    return;
            }

            Transform parent = spawnParent != null ? spawnParent : transform;
            bool hasAsset = combinationAsset != null;
            bool hasTextConfig = jsonOrTextConfig != null;
            if (hasAsset == hasTextConfig)
            {
                throw new InvalidOperationException(
                    $"{nameof(IndicatorCombinationSpawner)} '{name}' requires exactly " +
                    "one config source: assign either a combination asset or a JSON/TXT " +
                    "TextAsset.");
            }

            instance = hasAsset
                ? IndicatorCombinationFactory.Create(parent, combinationAsset)
                : IndicatorCombinationFactory.Create(parent, jsonOrTextConfig);

            if (showAllAfterSpawn) instance.Show();
            onSpawned.Invoke();
        }

        /// <summary>Spawns a config supplied by code while preserving no-code controls.</summary>
        public IndicatorCombinationInstance Spawn(IndicatorCombinationConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (instance != null && replaceExisting) Despawn();
            if (instance != null) return instance;

            Transform parent = spawnParent != null ? spawnParent : transform;
            instance = IndicatorCombinationFactory.Create(parent, config);
            if (showAllAfterSpawn) instance.Show();
            onSpawned.Invoke();
            return instance;
        }

        public IndicatorCombinationInstance Spawn(IndicatorCombinationAsset asset)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            combinationAsset = asset;
            jsonOrTextConfig = null;
            Spawn();
            return instance;
        }

        public IndicatorCombinationInstance SpawnFromJson(string json)
        {
            if (instance != null && replaceExisting) Despawn();
            if (instance != null) return instance;

            Transform parent = spawnParent != null ? spawnParent : transform;
            instance = IndicatorCombinationFactory.CreateFromJson(parent, json);
            if (showAllAfterSpawn) instance.Show();
            onSpawned.Invoke();
            return instance;
        }

        public void Despawn()
        {
            if (instance == null) return;
            IndicatorCombinationInstance removed = instance;
            instance = null;
            removed.Despawn();
            onDespawned.Invoke();
        }

        public void Show()
        {
            if (instance == null) Spawn();
            if (instance != null) instance.Show();
        }

        public void Hide()
        {
            if (instance != null) instance.Hide();
        }

        public void ToggleVisible()
        {
            if (instance == null)
            {
                Show();
                return;
            }

            bool anyVisible = false;
            foreach (IIndicator indicator in instance.Indicators)
            {
                if (indicator.IsVisible)
                {
                    anyVisible = true;
                    break;
                }
            }
            instance.ToggleAim(anyVisible == false);
        }

        public void SetFillAmount(float value)
        {
            if (instance != null) instance.SetFillAmount(value);
        }

        public void AnimateFill()
        {
            if (instance != null) instance.AnimateFill();
        }

        public void UpdateAim(Vector2 aimDirection)
        {
            if (instance != null) instance.UpdateAim(aimDirection);
        }

        /// <summary>UnityEvent-friendly two-float aim helper.</summary>
        public void UpdateAim(float horizontal, float vertical)
        {
            UpdateAim(new Vector2(horizontal, vertical));
        }
    }
}

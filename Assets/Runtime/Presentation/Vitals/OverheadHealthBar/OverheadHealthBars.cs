using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.OverheadHealthBar
{
    /// <summary>
    /// HUD host that keeps one overhead Health bar on every living non-boss, non-player Health entity.
    /// Follows each entity after the camera so the bar tracks the screen-space projection.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class OverheadHealthBars : MonoBehaviour
    {
        [SerializeField]
        private OverheadHealthBar platePrefab;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private float screenOffsetY = 8f;

        private readonly Dictionary<HealthBehaviour, OverheadHealthBar> plates = new();
        private readonly List<HealthBehaviour> stale = new();
        private RectTransform canvas;

        private void Awake()
        {
            this.canvas = (RectTransform)this.transform;
        }

        private void LateUpdate()
        {
            if (this.platePrefab == null || this.signalBus == null)
            {
                return;
            }

            this.SyncPlates();
            this.FollowPlates();
        }

        private void OnDestroy()
        {
            foreach (var pair in this.plates)
            {
                if (pair.Value != null)
                {
                    pair.Value.DisposePresenters();
                }
            }

            this.plates.Clear();
        }

        private void SyncPlates()
        {
            var playerRoot = this.playerService != null ? this.playerService.Player?.Root : null;
            var found = Object.FindObjectsByType<HealthBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var seen = new HashSet<HealthBehaviour>();

            for (var i = 0; i < found.Length; i++)
            {
                var health = found[i];
                if (!OverheadHealthBarRules.ShouldShow(health, playerRoot))
                {
                    continue;
                }

                seen.Add(health);
                if (this.plates.ContainsKey(health))
                {
                    continue;
                }

                var plate = Instantiate(this.platePrefab, this.transform, false);
                plate.name = $"OverheadHealthBar ({health.name})";
                plate.Bind(health, this.signalBus);
                this.plates.Add(health, plate);
            }

            this.stale.Clear();
            foreach (var pair in this.plates)
            {
                if (pair.Key == null || !seen.Contains(pair.Key))
                {
                    this.stale.Add(pair.Key);
                }
            }

            for (var i = 0; i < this.stale.Count; i++)
            {
                var key = this.stale[i];
                if (this.plates.TryGetValue(key, out var plate) && plate != null)
                {
                    plate.DisposePresenters();
                    Destroy(plate.gameObject);
                }

                this.plates.Remove(key);
            }
        }

        private void FollowPlates()
        {
            var camera = Camera.main;
            foreach (var pair in this.plates)
            {
                if (pair.Value != null)
                {
                    pair.Value.Follow(camera, this.canvas, this.screenOffsetY);
                }
            }
        }
    }
}

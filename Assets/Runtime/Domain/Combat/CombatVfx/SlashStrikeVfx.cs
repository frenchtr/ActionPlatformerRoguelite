using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.CombatVfx
{
    /// <summary>
    /// Plays the slash crescent across the approach to a strike, then the impact burst on that frame.
    /// A second place call moves the live crescent and does not restart it.
    /// </summary>
    public sealed class SlashStrikeVfx : MonoBehaviour
    {
        [SerializeField]
        private GameObject slashPrefab;

        [SerializeField]
        private GameObject impactPrefab;

        [SerializeField]
        [Tooltip("Extra euler applied before the facing yaw. Aims the arc into the side-view plane.")]
        private Vector3 eulerOffset;

        [SerializeField]
        [Range(0.05f, 1f)]
        [Tooltip("Point in the crescent's visible life that lands on the strike. 1 is the end of that life.")]
        private float contactFraction = 1f;

        [SerializeField]
        [Tooltip("Authored width of the slash at scale 1. The instance scales so that width matches the hit volume.")]
        private float referenceSpan = 2f;

        [SerializeField]
        private float scaleMultiplier = 1f;

        private readonly List<GameObject> slashPool = new();
        private readonly List<GameObject> impactPool = new();
        private readonly List<LiveBurst> liveImpacts = new();
        private GameObject slashInstance;
        private float slashVisibleLifetime = 0.5f;
        private float impactLifetime = 1f;
        private bool strikeOpen;
        private Vector3 placedSize = Vector3.one;

        public bool IsPlaying => this.slashInstance != null;

        private void OnDisable()
        {
            this.Cancel();
            this.ReleaseLiveImpacts();
        }

        private void OnDestroy()
        {
            DestroyPool(this.slashPool);
            DestroyPool(this.impactPool);
            this.slashInstance = null;
        }

        private void Update()
        {
            for (var i = this.liveImpacts.Count - 1; i >= 0; i--)
            {
                if (UnityEngine.Time.time < this.liveImpacts[i].ReleaseAt)
                {
                    continue;
                }

                this.Return(this.impactPool, this.liveImpacts[i].Instance);
                this.liveImpacts.RemoveAt(i);
            }
        }

        public void Begin(Vector3 center, int facingSign, Vector3 size, float approachSeconds)
        {
            if (this.slashInstance != null)
            {
                this.Place(this.slashInstance, center, facingSign, size);
                return;
            }

            if (this.slashPrefab == null)
            {
                return;
            }

            this.slashInstance = this.Rent(this.slashPool, this.slashPrefab);
            this.slashVisibleLifetime = VisibleLifetime(this.slashInstance);
            this.Place(this.slashInstance, center, facingSign, size);
            var contact = this.slashVisibleLifetime * Mathf.Clamp(this.contactFraction, 0.05f, 1f);
            var speed = contact / Mathf.Max(0.01f, approachSeconds);
            Restart(this.slashInstance, speed);
            this.strikeOpen = true;
        }

        public void Move(Vector3 center, int facingSign, Vector3 size)
        {
            if (this.slashInstance == null)
            {
                return;
            }

            this.Place(this.slashInstance, center, facingSign, size);
        }

        public void Impact(Vector3 center, int facingSign)
        {
            this.ReleaseSlash();
            if (!this.strikeOpen || this.impactPrefab == null)
            {
                this.strikeOpen = false;
                return;
            }

            this.strikeOpen = false;
            var impact = this.Rent(this.impactPool, this.impactPrefab);
            this.impactLifetime = BurstLifetime(impact);
            this.Place(impact, center, facingSign, this.placedSize);
            Restart(impact, 1f);
            this.liveImpacts.Add(new LiveBurst
            {
                Instance = impact,
                ReleaseAt = UnityEngine.Time.time + this.impactLifetime,
            });
        }

        public void Cancel()
        {
            this.ReleaseSlash();
            this.strikeOpen = false;
        }

        /// <summary>
        /// Drops the crescent and leaves the strike armed, so a later hit can still spawn the burst.
        /// </summary>
        public void EndApproach()
        {
            this.ReleaseSlash();
        }

        private void ReleaseSlash()
        {
            if (this.slashInstance == null)
            {
                return;
            }

            this.Return(this.slashPool, this.slashInstance);
            this.slashInstance = null;
        }

        private void ReleaseLiveImpacts()
        {
            for (var i = 0; i < this.liveImpacts.Count; i++)
            {
                this.Return(this.impactPool, this.liveImpacts[i].Instance);
            }

            this.liveImpacts.Clear();
        }

        private void Place(GameObject instance, Vector3 center, int facingSign, Vector3 size)
        {
            this.placedSize = size;
            var yaw = facingSign < 0 ? 0f : 180f;
            var rotation = Quaternion.Euler(this.eulerOffset.x, this.eulerOffset.y + yaw, this.eulerOffset.z);
            var span = Mathf.Max(size.x, size.y);
            var scale = Mathf.Max(0.01f, span) / Mathf.Max(0.01f, this.referenceSpan);
            scale *= Mathf.Max(0.01f, this.scaleMultiplier);
            instance.transform.SetParent(null, true);
            instance.transform.SetPositionAndRotation(center, rotation);
            instance.transform.localScale = Vector3.one * scale;
        }

        private GameObject Rent(List<GameObject> pool, GameObject prefab)
        {
            for (var i = 0; i < pool.Count; i++)
            {
                var candidate = pool[i];
                if (candidate != null && !candidate.activeSelf)
                {
                    return candidate;
                }
            }

            var created = Instantiate(prefab, this.transform);
            created.SetActive(false);
            pool.Add(created);
            return created;
        }

        private void Return(List<GameObject> pool, GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            StopAndClear(instance);
            instance.SetActive(false);
            if (!pool.Contains(instance))
            {
                pool.Add(instance);
            }
        }

        private static void Restart(GameObject instance, float simulationSpeed)
        {
            var systems = instance.GetComponentsInChildren<ParticleSystem>(true);
            for (var i = 0; i < systems.Length; i++)
            {
                var main = systems[i].main;
                main.simulationSpeed = simulationSpeed;
                main.useUnscaledTime = false;
                main.playOnAwake = false;
            }

            StopAndClear(instance);
            instance.SetActive(true);
            var root = instance.GetComponent<ParticleSystem>();
            if (root != null)
            {
                root.Play(true);
                return;
            }

            for (var i = 0; i < systems.Length; i++)
            {
                systems[i].Play(true);
            }
        }

        private static void StopAndClear(GameObject instance)
        {
            var root = instance.GetComponent<ParticleSystem>();
            if (root != null)
            {
                root.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                return;
            }

            var systems = instance.GetComponentsInChildren<ParticleSystem>(true);
            for (var i = 0; i < systems.Length; i++)
            {
                systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private static float VisibleLifetime(GameObject prefab)
        {
            var root = prefab.GetComponent<ParticleSystem>();
            var renderer = prefab.GetComponent<ParticleSystemRenderer>();
            if (root != null
                && renderer != null
                && renderer.renderMode == ParticleSystemRenderMode.Mesh)
            {
                return Mathf.Max(0.01f, CurveMax(root.main.startLifetime));
            }

            return BurstLifetime(prefab);
        }

        private static float BurstLifetime(GameObject prefab)
        {
            var systems = prefab.GetComponentsInChildren<ParticleSystem>(true);
            var life = 0.5f;
            for (var i = 0; i < systems.Length; i++)
            {
                var main = systems[i].main;
                life = Mathf.Max(life, main.duration, CurveMax(main.startLifetime));
            }

            return life;
        }

        private static float CurveMax(ParticleSystem.MinMaxCurve curve)
        {
            switch (curve.mode)
            {
                case ParticleSystemCurveMode.TwoConstants:
                    return Mathf.Max(curve.constantMin, curve.constantMax);
                case ParticleSystemCurveMode.Curve:
                case ParticleSystemCurveMode.TwoCurves:
                    return Mathf.Max(0.01f, curve.curveMultiplier);
                default:
                    return Mathf.Max(0.01f, curve.constant);
            }
        }

        private static void DestroyPool(List<GameObject> pool)
        {
            for (var i = 0; i < pool.Count; i++)
            {
                if (pool[i] != null)
                {
                    Destroy(pool[i]);
                }
            }

            pool.Clear();
        }

        private struct LiveBurst
        {
            public GameObject Instance;
            public float ReleaseAt;
        }
    }
}

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    using System.Collections.Generic;
    using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
    using UnityEngine;

    /// <summary>
    /// One warning for a whole wave: a ground disc at each spawn point and a pillar that
    /// grows until it covers the enemy. Markers in a wave start a short beat apart.
    /// </summary>
    public sealed class SpawnTelegraphView : MonoBehaviour
    {
        private const string ResourceName = "SpawnTelegraph";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Color CircleColor = new Color(0.45f, 0.2f, 0.95f, 1f);
        private static readonly Color PillarColor = new Color(0.72f, 0.55f, 1f, 1f);

        private readonly List<Marker> markers = new List<Marker>();
        private readonly List<int> readyIndices = new List<int>();
        private Material sharedMaterial;
        private float coverRadius = SpawnTelegraphTiming.MinimumCoverRadius;
        private float warningSeconds = SpawnTelegraphTiming.WarningSeconds;
        private float staggerSeconds;
        private float elapsed;
        private bool ownsMaterial;

        /// <summary>How many markers are still in the scene.</summary>
        public int MarkerCount => this.markers.Count;

        /// <summary>Opacity of the first marker. Every marker starts fully opaque.</summary>
        public float Opacity => this.markers.Count == 0 ? 0f : this.markers[0].Opacity;

        /// <summary>Current pillar radius of the first marker.</summary>
        public float PillarRadius => this.PillarRadiusAt(0);

        public float PillarRadiusAt(int index)
        {
            var marker = this.Find(index);
            return marker == null ? 0f : marker.Progress * marker.CoverRadius;
        }

        public float OpacityAt(int index)
        {
            var marker = this.Find(index);
            return marker == null ? 0f : marker.Opacity;
        }

        public bool IsFading
        {
            get
            {
                for (var i = 0; i < this.markers.Count; i++)
                {
                    if (this.markers[i].Fading)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Builds one ground disc and one pillar per position. Pillars start at radius 0.</summary>
        public void Begin(
            IReadOnlyList<Vector3> positions,
            float coverRadius,
            float circleDiameter,
            float pillarHeight,
            float warningSeconds = SpawnTelegraphTiming.WarningSeconds,
            float staggerSeconds = 0f,
            IReadOnlyList<float> coverRadii = null)
        {
            this.Clear();
            this.coverRadius = Mathf.Max(0.05f, coverRadius);
            this.warningSeconds = Mathf.Max(0.01f, warningSeconds);
            this.staggerSeconds = Mathf.Max(0f, staggerSeconds);
            this.elapsed = 0f;
            if (positions == null)
            {
                return;
            }

            var material = this.ResolveMaterial();
            for (var i = 0; i < positions.Count; i++)
            {
                var markerRadius = this.coverRadius;
                if (coverRadii != null && i < coverRadii.Count && coverRadii[i] > 0f)
                {
                    markerRadius = Mathf.Max(0.05f, coverRadii[i]);
                }

                var diameter = Mathf.Max(circleDiameter, markerRadius * 2f + 0.4f);
                var markerObject = new GameObject("SpawnTelegraph");
                markerObject.transform.SetParent(this.transform, false);
                markerObject.transform.position = positions[i];
                this.markers.Add(new Marker(
                    i,
                    markerObject.transform,
                    CreateDisc(markerObject.transform, diameter, material),
                    CreatePillar(markerObject.transform, pillarHeight, material),
                    markerRadius));
            }

            this.Apply();
        }

        /// <summary>Grows every pillar by the same amount. Used when a wave has no stagger.</summary>
        public void SetGrowth(float progress)
        {
            if (this.IsFading)
            {
                return;
            }

            var clamped = Mathf.Clamp01(progress);
            this.elapsed = clamped * this.warningSeconds;
            for (var i = 0; i < this.markers.Count; i++)
            {
                var marker = this.markers[i];
                if (marker.Fading || marker.Released)
                {
                    continue;
                }

                marker.Progress = clamped;
                marker.Opacity = 1f;
            }

            this.Apply();
        }

        /// <summary>Advances each marker's own clock. Later markers start growing later.</summary>
        public void Advance(float deltaTime)
        {
            if (deltaTime < 0f || this.markers.Count == 0)
            {
                return;
            }

            this.elapsed += deltaTime;
            for (var i = 0; i < this.markers.Count; i++)
            {
                var marker = this.markers[i];
                if (marker.Fading || marker.Released)
                {
                    continue;
                }

                var local = this.elapsed - (marker.Index * this.staggerSeconds);
                marker.Progress = local <= 0f ? 0f : Mathf.Clamp01(local / this.warningSeconds);
                marker.Opacity = 1f;
            }

            this.Apply();
        }

        /// <summary>Wave indices whose pillars have just reached cover and have not been claimed.</summary>
        public List<int> CollectReady()
        {
            this.readyIndices.Clear();
            for (var i = 0; i < this.markers.Count; i++)
            {
                var marker = this.markers[i];
                if (marker.Released || marker.Fading || marker.Progress < 1f)
                {
                    continue;
                }

                marker.Released = true;
                this.readyIndices.Add(marker.Index);
            }

            return this.readyIndices;
        }

        public void BeginFade(float fadeSeconds)
        {
            for (var i = 0; i < this.markers.Count; i++)
            {
                this.StartFade(this.markers[i], fadeSeconds, deferTick: false);
            }
        }

        public void BeginFade(int index, float fadeSeconds, bool deferTick = false)
        {
            var marker = this.Find(index);
            if (marker == null)
            {
                return;
            }

            this.StartFade(marker, fadeSeconds, deferTick);
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime < 0f)
            {
                return;
            }

            for (var i = this.markers.Count - 1; i >= 0; i--)
            {
                var marker = this.markers[i];
                if (!marker.Fading)
                {
                    continue;
                }

                if (marker.SkipFadeTick)
                {
                    marker.SkipFadeTick = false;
                    continue;
                }

                var duration = Mathf.Max(0.0001f, marker.FadeDuration);
                marker.FadeElapsed += deltaTime;
                var fade = Mathf.Clamp01(marker.FadeElapsed / duration);
                marker.Opacity = 1f - fade;
                if (fade >= 1f)
                {
                    DestroyNow(marker.Root.gameObject);
                    this.markers.RemoveAt(i);
                }
            }

            this.Apply();
        }

        public bool TryCopyPosition(int index, out Vector3 position)
        {
            var marker = this.Find(index);
            if (marker == null)
            {
                position = default;
                return false;
            }

            position = marker.Root.position;
            return true;
        }

        /// <summary>
        /// Remembers which enemy this marker is warning for, so a kill can drop that marker
        /// before the fade finishes.
        /// </summary>
        public void BindCombatant(int index, GameObject combatant)
        {
            var marker = this.Find(index);
            if (marker == null || combatant == null)
            {
                return;
            }

            if (!combatant.TryGetComponent(out HealthBehaviour health))
            {
                return;
            }

            marker.HasCombatant = true;
            marker.Combatant = health;
        }

        /// <summary>
        /// Drops markers whose enemy is already dead. A cleared fight stops ticking, so the
        /// fade would otherwise leave the pillar in the room.
        /// </summary>
        public void DismissDeadCombatants()
        {
            var removed = false;
            for (var i = this.markers.Count - 1; i >= 0; i--)
            {
                if (!IsCombatantGone(this.markers[i]))
                {
                    continue;
                }

                if (this.markers[i].Root != null)
                {
                    DestroyNow(this.markers[i].Root.gameObject);
                }

                this.markers.RemoveAt(i);
                removed = true;
            }

            if (removed)
            {
                this.Apply();
            }
        }

        public void Clear()
        {
            for (var i = 0; i < this.markers.Count; i++)
            {
                if (this.markers[i].Root != null)
                {
                    DestroyNow(this.markers[i].Root.gameObject);
                }
            }

            this.markers.Clear();
            this.readyIndices.Clear();
            this.elapsed = 0f;
        }

        private void OnDestroy()
        {
            if (this.ownsMaterial && this.sharedMaterial != null)
            {
                DestroyNow(this.sharedMaterial);
            }
        }

        private void StartFade(Marker marker, float fadeSeconds, bool deferTick)
        {
            if (marker.Fading)
            {
                return;
            }

            marker.Fading = true;
            marker.Released = true;
            marker.SkipFadeTick = deferTick;
            marker.FadeDuration = Mathf.Max(0.0001f, fadeSeconds);
            marker.FadeElapsed = 0f;
            marker.Progress = 1f;
            marker.Opacity = 1f;
            this.Apply();
        }

        private static bool IsCombatantGone(Marker marker)
        {
            if (!marker.HasCombatant)
            {
                return false;
            }

            if (marker.Combatant == null)
            {
                return true;
            }

            var health = marker.Combatant.Health;
            return health != null && health.Current.Value <= 0f;
        }

        private Marker Find(int index)
        {
            for (var i = 0; i < this.markers.Count; i++)
            {
                if (this.markers[i].Index == index)
                {
                    return this.markers[i];
                }
            }

            return null;
        }

        private void Apply()
        {
            for (var i = 0; i < this.markers.Count; i++)
            {
                var marker = this.markers[i];
                var radius = marker.Progress * marker.CoverRadius;
                var pillarScale = marker.Pillar.localScale;
                marker.Pillar.localScale = new Vector3(radius * 2f, pillarScale.y, radius * 2f);
                this.SetColor(marker.Circle, CircleColor, marker.Opacity);
                this.SetColor(marker.Pillar, PillarColor, marker.Opacity);
            }
        }

        private void SetColor(Transform target, Color color, float opacity)
        {
            var renderer = target.GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }

            var tinted = color;
            tinted.a = opacity;
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, tinted);
            renderer.SetPropertyBlock(block);
        }

        private Material ResolveMaterial()
        {
            if (this.sharedMaterial != null)
            {
                return this.sharedMaterial;
            }

            var source = Resources.Load<Material>(ResourceName);
            if (source != null)
            {
                this.sharedMaterial = source;
                return this.sharedMaterial;
            }

            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            if (shader == null)
            {
                return null;
            }

            this.sharedMaterial = new Material(shader);
            this.ownsMaterial = true;
            return this.sharedMaterial;
        }

        private static Transform CreateDisc(Transform parent, float diameter, Material material)
        {
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "RuneCircle";
            disc.transform.SetParent(parent, false);
            disc.transform.localRotation = Quaternion.identity;
            disc.transform.localPosition = new Vector3(0f, SpawnTelegraphTiming.CircleGroundLift, 0f);
            disc.transform.localScale = new Vector3(
                diameter,
                SpawnTelegraphTiming.CircleThickness * 0.5f,
                diameter);
            PreparePrimitive(disc, material);
            return disc.transform;
        }

        private static Transform CreatePillar(Transform parent, float height, Material material)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "LightPillar";
            pillar.transform.SetParent(parent, false);
            var length = Mathf.Max(0.1f, height);
            pillar.transform.localPosition = new Vector3(0f, length * 0.5f, 0f);
            pillar.transform.localScale = new Vector3(0f, length * 0.5f, 0f);
            PreparePrimitive(pillar, material);
            return pillar.transform;
        }

        private static void PreparePrimitive(GameObject primitive, Material material)
        {
            StripCollider(primitive);
            var renderer = primitive.GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }

            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static void StripCollider(GameObject primitive)
        {
            var collider = primitive.GetComponent<Collider>();
            if (collider == null)
            {
                return;
            }

            DestroyImmediate(collider);
        }

        private static void DestroyNow(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        private sealed class Marker
        {
            public Marker(int index, Transform root, Transform circle, Transform pillar, float coverRadius)
            {
                this.Index = index;
                this.Root = root;
                this.Circle = circle;
                this.Pillar = pillar;
                this.CoverRadius = coverRadius > 0f ? coverRadius : SpawnTelegraphTiming.MinimumCoverRadius;
                this.Opacity = 1f;
            }

            public int Index { get; }

            public float CoverRadius { get; }

            public Transform Root { get; }

            public Transform Circle { get; }

            public Transform Pillar { get; }

            public float Progress { get; set; }

            public float Opacity { get; set; }

            public bool Fading { get; set; }

            public bool Released { get; set; }

            public bool HasCombatant { get; set; }

            public HealthBehaviour Combatant { get; set; }

            public bool SkipFadeTick { get; set; }

            public float FadeDuration { get; set; }

            public float FadeElapsed { get; set; }
        }
    }
}

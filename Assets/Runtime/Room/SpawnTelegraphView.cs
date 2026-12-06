using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Rune circle plus a pillar that grows from radius 0 until it covers the spawn,
    /// then fades out with the circle.
    /// </summary>
    public sealed class SpawnTelegraphView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private const string MaterialResourcePath = "SpawnTelegraph";

        private static readonly Color CircleColor = new(0.45f, 0.2f, 0.95f, 1f);
        private static readonly Color PillarColor = new(0.72f, 0.55f, 1f, 1f);

        private readonly List<Marker> markers = new();
        private Material material;
        private MaterialPropertyBlock propertyBlock;
        private float coverRadius = SpawnTelegraphTiming.MinimumCoverRadius;
        private float pillarHeight = SpawnTelegraphTiming.PillarHeight;
        private float opacity = 1f;
        private bool fading;
        private float fadeDuration;
        private float fadeElapsed;

        public int MarkerCount => this.markers.Count;

        public float PillarRadius { get; private set; }

        public float Opacity => this.opacity;

        public bool IsFading => this.fading;

        public void Begin(Vector3[] positions, float coverRadius, float circleDiameter, float pillarHeight)
        {
            this.Clear();
            this.coverRadius = Mathf.Max(0.01f, coverRadius);
            this.pillarHeight = Mathf.Max(0.1f, pillarHeight);
            this.opacity = 1f;
            this.fading = false;
            this.fadeElapsed = 0f;
            this.PillarRadius = 0f;

            if (positions == null || positions.Length == 0)
            {
                return;
            }

            this.EnsureMaterial();
            for (var i = 0; i < positions.Length; i++)
            {
                this.markers.Add(this.CreateMarker(positions[i], circleDiameter));
            }

            this.SetGrowth(0f);
        }

        public void SetGrowth(float progress)
        {
            if (this.fading)
            {
                return;
            }

            var clamped = Mathf.Clamp01(progress);
            this.PillarRadius = clamped * this.coverRadius;
            this.opacity = 1f;
            this.Apply();
        }

        public void BeginFade(float fadeSeconds)
        {
            if (this.markers.Count == 0)
            {
                return;
            }

            this.fading = false;
            this.SetGrowth(1f);
            this.fading = true;
            this.fadeDuration = Mathf.Max(0f, fadeSeconds);
            this.fadeElapsed = 0f;
            if (this.fadeDuration <= 0f)
            {
                this.Clear();
            }
        }

        public void Tick(float deltaTime)
        {
            if (!this.fading || this.markers.Count == 0)
            {
                return;
            }

            this.fadeElapsed += Mathf.Max(0f, deltaTime);
            var t = this.fadeDuration <= 0f ? 1f : Mathf.Clamp01(this.fadeElapsed / this.fadeDuration);
            this.opacity = 1f - t;
            this.Apply();
            if (t >= 1f)
            {
                this.Clear();
            }
        }

        public void CopyMarkerPositions(Vector3[] destination)
        {
            if (destination == null)
            {
                return;
            }

            var count = Mathf.Min(destination.Length, this.markers.Count);
            for (var i = 0; i < count; i++)
            {
                if (this.markers[i].Root != null)
                {
                    destination[i] = this.markers[i].Root.transform.position;
                }
            }
        }

        public void Clear()
        {
            for (var i = 0; i < this.markers.Count; i++)
            {
                if (this.markers[i].Root != null)
                {
                    DestroyNow(this.markers[i].Root);
                }
            }

            this.markers.Clear();
            this.fading = false;
            this.PillarRadius = 0f;
        }

        private Marker CreateMarker(Vector3 position, float circleDiameter)
        {
            var root = new GameObject("SpawnTelegraphMarker");
            root.transform.SetParent(this.transform, true);
            root.transform.position = position;
            root.transform.rotation = Quaternion.identity;

            var circle = CreateDisc("RuneCircle", root.transform, circleDiameter);
            var pillar = CreatePillar(root.transform);
            return new Marker(root, circle, pillar);
        }

        private Renderer CreateDisc(string name, Transform parent, float diameter)
        {
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = name;
            StripCollider(disc);
            disc.transform.SetParent(parent, false);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            disc.transform.localPosition = new Vector3(0f, diameter * 0.5f, 0f);
            // Built-in cylinder diameter is 1, so scale X/Z is the world diameter.
            // After the X rotation the disc faces the side-view camera.
            disc.transform.localScale = new Vector3(diameter, 0.06f, diameter);
            return this.PrepareRenderer(disc);
        }

        private Renderer CreatePillar(Transform parent)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "LightPillar";
            StripCollider(pillar);
            pillar.transform.SetParent(parent, false);
            pillar.transform.localPosition = new Vector3(0f, this.pillarHeight * 0.5f, 0f);
            pillar.transform.localScale = new Vector3(0f, this.pillarHeight * 0.5f, 0f);
            return this.PrepareRenderer(pillar);
        }

        private Renderer PrepareRenderer(GameObject target)
        {
            var renderer = target.GetComponent<Renderer>();
            if (this.material != null)
            {
                renderer.sharedMaterial = this.material;
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private void Apply()
        {
            var pillarScaleX = this.PillarRadius * 2f;
            var circleColor = CircleColor;
            circleColor.a = this.opacity;
            var pillarColor = PillarColor;
            pillarColor.a = this.opacity;

            for (var i = 0; i < this.markers.Count; i++)
            {
                var marker = this.markers[i];
                if (marker.Pillar != null)
                {
                    var scale = marker.Pillar.transform.localScale;
                    scale.x = pillarScaleX;
                    scale.z = pillarScaleX;
                    marker.Pillar.transform.localScale = scale;
                    this.ApplyColor(marker.Pillar, pillarColor);
                }

                if (marker.Circle != null)
                {
                    this.ApplyColor(marker.Circle, circleColor);
                }
            }
        }

        private void ApplyColor(Renderer renderer, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            this.propertyBlock ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(this.propertyBlock);
            this.propertyBlock.SetColor(BaseColorId, color);
            renderer.SetPropertyBlock(this.propertyBlock);
        }

        private void EnsureMaterial()
        {
            if (this.material != null)
            {
                return;
            }

            this.material = Resources.Load<Material>(MaterialResourcePath);
            if (this.material != null)
            {
                return;
            }

            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            if (shader == null)
            {
                return;
            }

            this.material = new Material(shader);
            this.material.SetFloat("_Surface", 1f);
            this.material.SetFloat("_ZWrite", 0f);
            this.material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            this.material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            this.material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            this.material.renderQueue = 3000;
        }

        private static void StripCollider(GameObject target)
        {
            var colliders = target.GetComponents<Collider>();
            for (var i = 0; i < colliders.Length; i++)
            {
                DestroyImmediate(colliders[i]);
            }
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

        private readonly struct Marker
        {
            public Marker(GameObject root, Renderer circle, Renderer pillar)
            {
                this.Root = root;
                this.Circle = circle;
                this.Pillar = pillar;
            }

            public GameObject Root { get; }
            public Renderer Circle { get; }
            public Renderer Pillar { get; }
        }
    }
}

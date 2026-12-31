using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Twinkle/sparkle that appears while a telegraphed attack is in its pre-impact
    /// parry/timed-block window. Shrinks and fades as the window closes. Silent — no SFX.
    /// </summary>
    public sealed class ParryWindowIndicator : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField]
        private Transform visual;

        [SerializeField]
        private Renderer visualRenderer;

        [SerializeField]
        private Color color = new(1f, 0.95f, 0.45f, 0.9f);

        [SerializeField]
        private float startScale = 0.55f;

        [SerializeField]
        private float endScale = 0.12f;

        [SerializeField]
        private Vector3 localOffset = new(0f, 1.4f, 0f);

        private Material material;
        private MaterialPropertyBlock propertyBlock;
        private bool shown;
        private float progress01;

        public bool IsShown => this.shown;

        /// <summary>
        /// 0 at window open (full size), 1 at window end (shrunk/faded).
        /// </summary>
        public float Progress01 => this.progress01;

        private void Awake()
        {
            this.propertyBlock = new MaterialPropertyBlock();
            this.EnsureVisual();
            this.Hide();
        }

        private void OnDisable()
        {
            this.Hide();
        }

        private void OnDestroy()
        {
            if (this.material != null)
            {
                DestroyOwned(this.material);
            }
        }

        /// <summary>
        /// Shows or updates the indicator. <paramref name="remaining"/> and
        /// <paramref name="windowDuration"/> drive shrink/fade (remaining→0 = closed).
        /// </summary>
        public void Show(float remaining, float windowDuration)
        {
            this.EnsureVisual();
            if (this.visual == null)
            {
                return;
            }

            var duration = Mathf.Max(0.01f, windowDuration);
            this.progress01 = 1f - Mathf.Clamp01(remaining / duration);
            var scale = Mathf.Lerp(this.startScale, this.endScale, this.progress01);
            var alpha = Mathf.Lerp(this.color.a, 0.05f, this.progress01);

            this.visual.localPosition = this.localOffset;
            this.visual.localScale = Vector3.one * scale;
            this.visual.gameObject.SetActive(true);

            var c = this.color;
            c.a = alpha;
            this.ApplyColor(c);
            this.shown = true;
        }

        public void Hide()
        {
            this.shown = false;
            this.progress01 = 0f;
            if (this.visual != null)
            {
                this.visual.gameObject.SetActive(false);
            }
        }

        private void EnsureVisual()
        {
            if (this.visual == null)
            {
                var existing = this.transform.Find("ParryWindowTwinkle");
                if (existing != null)
                {
                    this.visual = existing;
                }
                else
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    go.name = "ParryWindowTwinkle";
                    DestroyOwned(go.GetComponent<Collider>());
                    go.transform.SetParent(this.transform, false);
                    this.visual = go.transform;
                }
            }

            if (this.visualRenderer == null)
            {
                this.visualRenderer = this.visual.GetComponent<Renderer>();
            }

            if (this.visualRenderer != null && this.material == null)
            {
                this.material = this.CreateUnlitMaterial(this.color);
                this.visualRenderer.sharedMaterial = this.material;
                this.visualRenderer.shadowCastingMode = ShadowCastingMode.Off;
                this.visualRenderer.receiveShadows = false;
            }
        }

        private Material CreateUnlitMaterial(Color c)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Unlit/Color")
                         ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            if (mat.HasProperty(BaseColorId))
            {
                mat.SetColor(BaseColorId, c);
            }

            if (mat.HasProperty(ColorId))
            {
                mat.SetColor(ColorId, c);
            }

            mat.color = c;
            return mat;
        }

        private void ApplyColor(Color c)
        {
            if (this.visualRenderer == null)
            {
                return;
            }

            this.propertyBlock ??= new MaterialPropertyBlock();
            this.visualRenderer.GetPropertyBlock(this.propertyBlock);
            this.propertyBlock.SetColor(BaseColorId, c);
            if (this.visualRenderer.sharedMaterial != null && this.visualRenderer.sharedMaterial.HasProperty(ColorId))
            {
                this.propertyBlock.SetColor(ColorId, c);
            }

            this.visualRenderer.SetPropertyBlock(this.propertyBlock);
        }

        private static void DestroyOwned(Object owned)
        {
            if (owned == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Object.Destroy(owned);
            }
            else
            {
                Object.DestroyImmediate(owned);
            }
        }
    }
}

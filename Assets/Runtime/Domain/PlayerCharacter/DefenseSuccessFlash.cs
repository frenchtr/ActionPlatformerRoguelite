using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter
{
    /// <summary>
    /// Short expanding flash used for timed-block and parry success feedback.
    /// Lightweight cube pulse; no particles required.
    /// </summary>
    public sealed class DefenseSuccessFlash : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField]
        private float duration = 0.18f;

        [SerializeField]
        private float startScale = 0.35f;

        [SerializeField]
        private float endScale = 1.6f;

        [SerializeField]
        private Color timedBlockColor = new(0.45f, 0.9f, 1f, 0.85f);

        [SerializeField]
        private Color parryColor = new(1f, 0.92f, 0.35f, 0.9f);

        private Transform flashVisual;
        private Renderer flashRenderer;
        private Material flashMaterial;
        private MaterialPropertyBlock propertyBlock;
        private float remaining;
        private Color activeColor;

        private void Awake()
        {
            this.propertyBlock = new MaterialPropertyBlock();
            this.EnsureVisual();
            this.Hide();
        }

        private void OnDestroy()
        {
            if (this.flashMaterial != null)
            {
                Object.Destroy(this.flashMaterial);
            }
        }

        private void LateUpdate()
        {
            if (this.remaining <= 0f || this.flashVisual == null)
            {
                return;
            }

            this.remaining -= UnityEngine.Time.unscaledDeltaTime;
            var t = 1f - Mathf.Clamp01(this.remaining / Mathf.Max(0.01f, this.duration));
            var scale = Mathf.Lerp(this.startScale, this.endScale, t);
            this.flashVisual.localScale = Vector3.one * scale;

            var color = this.activeColor;
            color.a = Mathf.Lerp(this.activeColor.a, 0f, t);
            this.ApplyColor(color);

            if (this.remaining <= 0f)
            {
                this.Hide();
            }
        }

        public void PlayTimedBlock(Vector3 worldPosition)
        {
            this.Play(worldPosition, this.timedBlockColor);
        }

        public void PlayParry(Vector3 worldPosition)
        {
            this.Play(worldPosition, this.parryColor);
        }

        public void Play(Vector3 worldPosition, Color color)
        {
            this.EnsureVisual();
            if (this.flashVisual == null)
            {
                return;
            }

            this.activeColor = color;
            this.remaining = this.duration;
            this.flashVisual.position = worldPosition;
            this.flashVisual.localScale = Vector3.one * this.startScale;
            this.flashVisual.gameObject.SetActive(true);
            this.ApplyColor(color);
        }

        public bool IsPlaying => this.remaining > 0f;

        private void Hide()
        {
            this.remaining = 0f;
            if (this.flashVisual != null)
            {
                this.flashVisual.gameObject.SetActive(false);
            }
        }

        private void EnsureVisual()
        {
            if (this.flashVisual != null)
            {
                return;
            }

            var existing = this.transform.Find("DefenseSuccessFlashVisual");
            if (existing != null)
            {
                this.flashVisual = existing;
            }
            else
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "DefenseSuccessFlashVisual";
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(this.transform, false);
                this.flashVisual = go.transform;
            }

            this.flashRenderer = this.flashVisual.GetComponent<Renderer>();
            if (this.flashRenderer == null)
            {
                return;
            }

            this.flashMaterial = this.CreateUnlitMaterial(this.timedBlockColor);
            this.flashRenderer.sharedMaterial = this.flashMaterial;
            this.flashRenderer.shadowCastingMode = ShadowCastingMode.Off;
            this.flashRenderer.receiveShadows = false;
        }

        private Material CreateUnlitMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Unlit/Color")
                         ?? Shader.Find("Sprites/Default");
            var material = new Material(shader);
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, color);
            }

            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, color);
            }

            material.color = color;
            return material;
        }

        private void ApplyColor(Color color)
        {
            if (this.flashRenderer == null)
            {
                return;
            }

            this.propertyBlock ??= new MaterialPropertyBlock();
            this.flashRenderer.GetPropertyBlock(this.propertyBlock);
            this.propertyBlock.SetColor(BaseColorId, color);
            if (this.flashRenderer.sharedMaterial != null && this.flashRenderer.sharedMaterial.HasProperty(ColorId))
            {
                this.propertyBlock.SetColor(ColorId, color);
            }

            this.flashRenderer.SetPropertyBlock(this.propertyBlock);
        }
    }
}

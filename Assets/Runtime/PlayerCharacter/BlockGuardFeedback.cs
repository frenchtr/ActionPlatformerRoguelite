using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Readable hold-block pose: a small forward guard plate plus a soft body tint while blocking.
    /// </summary>
    public sealed class BlockGuardFeedback : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField]
        private Transform guardVisual;

        [SerializeField]
        private Renderer guardRenderer;

        [SerializeField]
        private Renderer[] bodyRenderers;

        [SerializeField]
        private Color guardColor = new(0.35f, 0.75f, 1f, 0.7f);

        [SerializeField]
        private Color bodyTintColor = new(0.45f, 0.7f, 1f, 1f);

        [SerializeField]
        [Range(0f, 1f)]
        private float bodyTintStrength = 0.45f;

        [SerializeField]
        private Vector3 guardLocalPosition = new(0.55f, 1f, 0f);

        [SerializeField]
        private Vector3 guardLocalScale = new(0.15f, 1.2f, 0.9f);

        private MaterialPropertyBlock propertyBlock;
        private Material guardMaterial;
        private Color[] bodyBaseColors;
        private bool shown;

        private void Awake()
        {
            this.propertyBlock = new MaterialPropertyBlock();
            this.EnsureGuardVisual();
            this.CacheBodyColors();
            this.Hide();
        }

        private void OnDisable()
        {
            this.Hide();
        }

        private void OnDestroy()
        {
            if (this.guardMaterial != null)
            {
                Object.Destroy(this.guardMaterial);
            }
        }

        public void Show(int facingSign)
        {
            if (this.guardVisual != null)
            {
                var sign = facingSign < 0 ? -1f : 1f;
                var local = this.guardLocalPosition;
                local.x = Mathf.Abs(local.x) * sign;
                this.guardVisual.localPosition = local;
                this.guardVisual.localScale = this.guardLocalScale;
                this.guardVisual.gameObject.SetActive(true);
                this.ApplyRendererColor(this.guardRenderer, this.guardColor);
            }

            this.ApplyBodyTint(true);
            this.shown = true;
        }

        public void Hide()
        {
            if (this.guardVisual != null)
            {
                this.guardVisual.gameObject.SetActive(false);
            }

            this.ApplyBodyTint(false);
            this.shown = false;
        }

        public bool IsShown => this.shown;

        private void EnsureGuardVisual()
        {
            if (this.guardVisual == null)
            {
                var existing = this.transform.Find("BlockGuardVisual");
                if (existing != null)
                {
                    this.guardVisual = existing;
                }
                else
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "BlockGuardVisual";
                    Object.Destroy(go.GetComponent<Collider>());
                    go.transform.SetParent(this.transform, false);
                    this.guardVisual = go.transform;
                }
            }

            if (this.guardRenderer == null)
            {
                this.guardRenderer = this.guardVisual.GetComponent<Renderer>();
            }

            if (this.guardRenderer != null && this.guardMaterial == null)
            {
                this.guardMaterial = this.CreateUnlitMaterial(this.guardColor);
                this.guardRenderer.sharedMaterial = this.guardMaterial;
                this.guardRenderer.shadowCastingMode = ShadowCastingMode.Off;
                this.guardRenderer.receiveShadows = false;
            }
        }

        private void CacheBodyColors()
        {
            if (this.bodyRenderers == null || this.bodyRenderers.Length == 0)
            {
                this.bodyRenderers = this.GetComponentsInChildren<Renderer>(true);
            }

            this.bodyBaseColors = new Color[this.bodyRenderers.Length];
            for (var i = 0; i < this.bodyRenderers.Length; i++)
            {
                var renderer = this.bodyRenderers[i];
                if (renderer == null)
                {
                    this.bodyBaseColors[i] = Color.white;
                    continue;
                }

                var mat = renderer.sharedMaterial;
                if (mat != null && mat.HasProperty(BaseColorId))
                {
                    this.bodyBaseColors[i] = mat.GetColor(BaseColorId);
                }
                else if (mat != null && mat.HasProperty(ColorId))
                {
                    this.bodyBaseColors[i] = mat.GetColor(ColorId);
                }
                else
                {
                    this.bodyBaseColors[i] = Color.white;
                }
            }
        }

        private void ApplyBodyTint(bool tinted)
        {
            if (this.bodyRenderers == null || this.bodyBaseColors == null)
            {
                return;
            }

            for (var i = 0; i < this.bodyRenderers.Length; i++)
            {
                var renderer = this.bodyRenderers[i];
                if (renderer == null || renderer == this.guardRenderer)
                {
                    continue;
                }

                var color = tinted
                    ? Color.Lerp(this.bodyBaseColors[i], this.bodyTintColor, this.bodyTintStrength)
                    : this.bodyBaseColors[i];
                this.ApplyRendererColor(renderer, color);
            }
        }

        private Material CreateUnlitMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            var material = new Material(shader);
            var opaque = color;
            opaque.a = 1f;
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, opaque);
            }

            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, opaque);
            }

            material.color = opaque;
            return material;
        }

        private void ApplyRendererColor(Renderer renderer, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            this.propertyBlock ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(this.propertyBlock);
            this.propertyBlock.SetColor(BaseColorId, color);
            if (renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty(ColorId))
            {
                this.propertyBlock.SetColor(ColorId, color);
            }

            renderer.SetPropertyBlock(this.propertyBlock);
        }
    }
}

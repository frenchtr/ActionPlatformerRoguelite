using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Active-phase swipe-area cube that matches the primary attack hit volume.
    /// </summary>
    public sealed class AttackSwipeFeedback : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField]
        private Transform activeVisual;

        [SerializeField]
        private Renderer activeRenderer;

        [SerializeField]
        private Color swipeColor = new(0.35f, 0.85f, 1f, 0.75f);

        private MaterialPropertyBlock propertyBlock;
        private Material activeMaterial;

        private void Awake()
        {
            this.propertyBlock = new MaterialPropertyBlock();

            if (this.activeVisual == null)
            {
                var existing = this.transform.Find("ActiveVisual");
                if (existing != null)
                {
                    this.activeVisual = existing;
                }
                else
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "ActiveVisual";
                    Object.Destroy(go.GetComponent<Collider>());
                    go.transform.SetParent(this.transform, false);
                    this.activeVisual = go.transform;
                }
            }

            if (this.activeRenderer == null)
            {
                this.activeRenderer = this.activeVisual.GetComponent<Renderer>();
            }

            this.EnsureActiveMaterial();
            this.Hide();
        }

        public void Show(Vector3 worldCenter, Vector3 size)
        {
            if (this.activeVisual == null)
            {
                return;
            }

            this.activeVisual.gameObject.SetActive(true);
            this.activeVisual.position = worldCenter;
            this.activeVisual.localScale = size;
            this.ApplyRendererColor(this.activeRenderer, this.swipeColor);
        }

        public void Hide()
        {
            if (this.activeVisual != null)
            {
                this.activeVisual.gameObject.SetActive(false);
            }
        }

        private void EnsureActiveMaterial()
        {
            if (this.activeRenderer == null)
            {
                return;
            }

            this.activeMaterial = this.CreateUnlitMaterial(this.swipeColor);
            this.activeRenderer.sharedMaterial = this.activeMaterial;
            this.activeRenderer.shadowCastingMode = ShadowCastingMode.Off;
            this.activeRenderer.receiveShadows = false;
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
            renderer.SetPropertyBlock(this.propertyBlock);
        }

        private void OnDestroy()
        {
            if (this.activeMaterial != null)
            {
                Object.Destroy(this.activeMaterial);
            }
        }
    }
}

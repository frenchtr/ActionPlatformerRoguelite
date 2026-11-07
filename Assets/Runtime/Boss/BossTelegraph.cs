using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Shows a tinted box mesh as a wind-up telegraph for boss attacks.
    /// </summary>
    public sealed class BossTelegraph : MonoBehaviour
    {
        [SerializeField]
        private Transform visual;

        [SerializeField]
        private Renderer visualRenderer;

        [SerializeField]
        private Color telegraphColor = new(1f, 0.85f, 0.15f, 0.55f);

        private MaterialPropertyBlock propertyBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            this.propertyBlock = new MaterialPropertyBlock();
            if (this.visual == null)
            {
                this.visual = this.transform;
            }

            if (this.visualRenderer == null)
            {
                this.visualRenderer = this.GetComponentInChildren<Renderer>();
            }

            this.Hide();
        }

        public void Show(Vector3 worldCenter, Vector3 size)
        {
            if (this.visual == null)
            {
                return;
            }

            this.visual.gameObject.SetActive(true);
            this.visual.position = worldCenter;
            this.visual.localScale = size;
            this.ApplyColor(this.telegraphColor);
        }

        public void Hide()
        {
            if (this.visual != null)
            {
                this.visual.gameObject.SetActive(false);
            }
        }

        private void ApplyColor(Color color)
        {
            if (this.visualRenderer == null)
            {
                return;
            }

            this.visualRenderer.GetPropertyBlock(this.propertyBlock);
            this.propertyBlock.SetColor(BaseColorId, color);
            this.visualRenderer.SetPropertyBlock(this.propertyBlock);
        }
    }
}

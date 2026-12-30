using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding
{
    /// <summary>
    /// Reads/writes a renderer color via <see cref="MaterialPropertyBlock"/> so shared
    /// materials are not mutated. Defaults to URP <c>_BaseColor</c> (telegraph / Lit).
    /// </summary>
    public sealed class RendererColorProperty : IAnimatedProperty<Color>
    {
        public const string DefaultColorPropertyName = "_BaseColor";
        public const string LegacyColorPropertyName = "_Color";

        private static readonly int BaseColorId = Shader.PropertyToID(DefaultColorPropertyName);
        private static readonly int LegacyColorId = Shader.PropertyToID(LegacyColorPropertyName);

        private readonly Renderer renderer;
        private readonly int materialIndex;
        private readonly int colorPropertyId;
        private readonly bool alsoSetLegacyColor;
        private readonly MaterialPropertyBlock propertyBlock = new MaterialPropertyBlock();

        public RendererColorProperty(
            Renderer renderer,
            int materialIndex = 0,
            string colorPropertyName = DefaultColorPropertyName,
            bool alsoSetLegacyColor = true)
        {
            this.renderer = renderer;
            this.materialIndex = Mathf.Max(0, materialIndex);
            this.colorPropertyId = string.IsNullOrEmpty(colorPropertyName)
                ? BaseColorId
                : Shader.PropertyToID(colorPropertyName);
            this.alsoSetLegacyColor = alsoSetLegacyColor;
        }

        public Color Read()
        {
            if (this.renderer == null)
            {
                return Color.white;
            }

            this.renderer.GetPropertyBlock(this.propertyBlock, this.materialIndex);
            if (this.propertyBlock.HasProperty(this.colorPropertyId))
            {
                return this.propertyBlock.GetColor(this.colorPropertyId);
            }

            var material = this.GetSharedMaterial();
            if (material != null)
            {
                if (material.HasProperty(this.colorPropertyId))
                {
                    return material.GetColor(this.colorPropertyId);
                }

                if (material.HasProperty(LegacyColorId))
                {
                    return material.GetColor(LegacyColorId);
                }
            }

            return Color.white;
        }

        public void Write(Color value)
        {
            if (this.renderer == null)
            {
                return;
            }

            this.renderer.GetPropertyBlock(this.propertyBlock, this.materialIndex);
            this.propertyBlock.SetColor(this.colorPropertyId, value);

            if (this.alsoSetLegacyColor)
            {
                var material = this.GetSharedMaterial();
                if (material != null && material.HasProperty(LegacyColorId))
                {
                    this.propertyBlock.SetColor(LegacyColorId, value);
                }
            }

            this.renderer.SetPropertyBlock(this.propertyBlock, this.materialIndex);
        }

        private Material GetSharedMaterial()
        {
            var materials = this.renderer.sharedMaterials;
            if (materials == null || this.materialIndex >= materials.Length)
            {
                return null;
            }

            return materials[this.materialIndex];
        }
    }
}

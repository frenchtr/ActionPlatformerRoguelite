using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
{
    /// <summary>
    /// Demo textures from Aim Indicators, one per shape the telegraphs use.
    /// </summary>
    public sealed class AimTelegraphArt : ScriptableObject
    {
        public Texture2D cone;

        public Texture2D line;

        public Texture2D target;

        public Texture2D parabolic;

        public Material coneMaterial;

        public Material lineMaterial;

        public Material targetMaterial;

        public Material parabolicMaterial;

        public Texture2D For(AimTelegraphShape shape)
        {
            switch (shape)
            {
                case AimTelegraphShape.Cone:
                    return this.cone;
                case AimTelegraphShape.Line:
                    return this.line;
                case AimTelegraphShape.Parabolic:
                    return this.parabolic;
                default:
                    return this.target;
            }
        }

        public Material MaterialFor(AimTelegraphShape shape)
        {
            switch (shape)
            {
                case AimTelegraphShape.Cone:
                    return this.coneMaterial;
                case AimTelegraphShape.Line:
                    return this.lineMaterial;
                case AimTelegraphShape.Parabolic:
                    return this.parabolicMaterial;
                default:
                    return this.targetMaterial;
            }
        }
    }
}

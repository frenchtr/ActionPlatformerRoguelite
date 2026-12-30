using TMPro;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.FloatingText
{
    /// <summary>
    /// One floating-number kind. Color, face, and size live here so a new kind
    /// does not need a code change.
    /// </summary>
    [CreateAssetMenu(
        fileName = "FloatingTextStyle",
        menuName = "Action Platformer/UI/Floating Text Style")]
    public sealed class FloatingTextStyle : ScriptableObject
    {
        [SerializeField]
        private Color color = Color.white;

        [SerializeField]
        private TMP_FontAsset font;

        [SerializeField]
        private float fontSize = 48f;

        [SerializeField]
        private FontStyles fontStyle = FontStyles.Normal;

        public Color Color => this.color;

        public TMP_FontAsset Font => this.font;

        public float FontSize => this.fontSize;

        public FontStyles FontStyle => this.fontStyle;

        public void Apply(TMP_Text text)
        {
            if (text == null)
            {
                return;
            }

            text.color = this.color;
            text.fontSize = this.fontSize;
            text.fontStyle = this.fontStyle;
            if (this.font != null)
            {
                text.font = this.font;
            }
        }
    }
}

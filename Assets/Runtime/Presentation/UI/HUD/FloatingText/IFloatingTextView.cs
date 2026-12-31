using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.FloatingText
{
    public interface IFloatingTextView
    {
        void Show(Vector2 canvasPoint, string label, FloatingTextStyle style, object stackKey);
    }
}

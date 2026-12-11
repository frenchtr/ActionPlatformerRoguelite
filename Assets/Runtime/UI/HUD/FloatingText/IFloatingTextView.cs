using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.FloatingText
{
    public interface IFloatingTextView
    {
        void Show(Vector2 canvasPoint, string label, FloatingTextStyle style, object stackKey);
    }
}

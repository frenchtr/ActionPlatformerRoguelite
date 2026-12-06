using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RemainingEnemyIndicator
{
    public interface IRemainingEnemyIndicatorView
    {
        void Hide();

        void Show(Vector2 anchoredPosition, float rotationZ, int count);
    }
}

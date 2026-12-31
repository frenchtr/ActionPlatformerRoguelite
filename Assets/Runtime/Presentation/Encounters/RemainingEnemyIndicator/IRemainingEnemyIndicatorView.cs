using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RemainingEnemyIndicator
{
    public interface IRemainingEnemyIndicatorView
    {
        void Hide();

        void Show(Vector2 anchoredPosition, float rotationZ, int count);
    }
}

using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.GameOver
{
    public interface IGameOverView
    {
        event Action RestartClicked;

        void Show();
        void Hide();
    }
}

using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.EliteVictoryBanner
{
    public interface IEliteVictoryBannerView
    {
        bool IsPlaying { get; }

        void Play(Action onFinished);

        void Reset();
    }
}

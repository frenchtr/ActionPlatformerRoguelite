using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.EliteVictoryBanner
{
    public interface IEliteVictoryBannerView
    {
        bool IsPlaying { get; }

        void Play(Action onFinished);

        void Reset();
    }
}

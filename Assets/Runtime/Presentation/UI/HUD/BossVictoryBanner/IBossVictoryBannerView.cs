using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.BossVictoryBanner
{
    public interface IBossVictoryBannerView
    {
        bool IsPlaying { get; }

        void Play(Action onFinished);

        void Reset();
    }
}

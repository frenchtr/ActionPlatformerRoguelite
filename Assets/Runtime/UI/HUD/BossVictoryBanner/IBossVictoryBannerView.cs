using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.BossVictoryBanner
{
    public interface IBossVictoryBannerView
    {
        bool IsPlaying { get; }

        void Play(Action onFinished);

        void Reset();
    }
}

using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.BossVictoryBanner
{
    public interface IBossVictoryBannerView
    {
        bool IsPlaying { get; }

        void Play(Action onFinished);

        void Reset();
    }
}

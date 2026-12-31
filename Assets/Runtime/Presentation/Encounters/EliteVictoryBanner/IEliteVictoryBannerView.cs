using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.EliteVictoryBanner
{
    public interface IEliteVictoryBannerView
    {
        bool IsPlaying { get; }

        void Play(Action onFinished);

        void Reset();
    }
}

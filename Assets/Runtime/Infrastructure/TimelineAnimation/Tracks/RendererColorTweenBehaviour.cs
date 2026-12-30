using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.Playables;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    [Serializable]
    public class RendererColorTweenBehaviour : PlayableBehaviour
    {
        public Color From = Color.white;
        public Color To = Color.white;
        public Ease Ease = Ease.Linear;
        public AnimationCurve CustomCurve;
        public ValueMode ValueMode = ValueMode.Absolute;
        public BlendMode BlendMode = BlendMode.Override;

        public EaseSettings CreateEaseSettings()
        {
            return new EaseSettings(this.Ease, this.CustomCurve);
        }
    }
}

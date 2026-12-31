using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.Playables;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    [Serializable]
    public class CanvasGroupTweenBehaviour : PlayableBehaviour
    {
        public float From = 0f;
        public float To = 1f;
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

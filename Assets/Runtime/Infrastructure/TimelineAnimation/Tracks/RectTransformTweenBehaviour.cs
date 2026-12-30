using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.Playables;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    [Serializable]
    public class RectTransformTweenBehaviour : PlayableBehaviour
    {
        public RectTransformChannel Channel = RectTransformChannel.AnchoredPosition;
        public Vector2 From = Vector2.zero;
        public Vector2 To = Vector2.zero;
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

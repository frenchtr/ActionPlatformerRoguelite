using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.Playables;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Tracks
{
    /// <summary>
    /// Runtime clip data for a transform tween. Does not write properties itself.
    /// </summary>
    [Serializable]
    public class TransformTweenBehaviour : PlayableBehaviour
    {
        public TransformChannel Channel = TransformChannel.Position;

        public Vector3 From = Vector3.zero;

        public Vector3 To = Vector3.zero;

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

using System;
using PrimeTween;
using UnityEngine.Playables;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing
{
    /// <summary>
    /// One scale. A composed scope is a factor of its <see cref="TimeClock"/>.
    /// A local scope writes its scale onto the animations it adopts.
    /// </summary>
    public interface ITimeScope : IDisposable
    {
        float Scale { get; }

        /// <summary>
        /// Sets this scope's scale. A negative value is rejected and the previous scale stays.
        /// </summary>
        void SetScale(float scale);

        void Adopt(Tween tween);

        void Adopt(Sequence sequence);

        void Adopt(PlayableDirector director);
    }
}

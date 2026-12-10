using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar
{
    public interface IXpOrbFlight
    {
        /// <summary>
        /// Plays the world pop, then flies <paramref name="orbCount"/> motes into the bar.
        /// Returns false when the origin cannot be shown. The first arrival fires once.
        /// Each finished mote, including the first, fires <paramref name="onOrbFinished"/>.
        /// </summary>
        bool TryLaunch(
            Vector3 origin,
            int orbCount,
            float scale,
            Action onFirstArrived,
            Action onOrbFinished);

        void EmphasizeOne();

        void CancelAll();
    }
}

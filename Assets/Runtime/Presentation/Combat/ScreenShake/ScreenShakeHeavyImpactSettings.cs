using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake
{
    /// <summary>
    /// Envelope for the boss-slam impulse. Kept off the hit-shake source so hit duration stays short.
    /// </summary>
    [Serializable]
    public sealed class ScreenShakeHeavyImpactSettings
    {
        [Tooltip("Uniform impulse length in seconds. Longer than the 0.12s hit shake.")]
        public float ImpulseDuration = 0.28f;

        public ScreenShakeVelocitySettings Velocity = new()
        {
            X = new Vector2(-0.5f, 0.5f),
            Y = new Vector2(-1.6f, -1.2f),
            Z = new Vector2(-0.08f, 0.08f),
        };
    }
}

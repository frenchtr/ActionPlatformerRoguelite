using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// One effect on a Condition template, with the ratio that scales Condition Magnitude.
    /// Ratio 0 means the effect ignores the Condition Magnitude.
    /// </summary>
    [Serializable]
    public struct EffectEntry
    {
        [SerializeField]
        private EffectTemplate effect;

        [SerializeField]
        private float ratio;

        public EffectEntry(EffectTemplate effect, float ratio)
        {
            this.effect = effect;
            this.ratio = ratio;
        }

        public EffectTemplate Effect => this.effect;

        public float Ratio => this.ratio;
    }
}

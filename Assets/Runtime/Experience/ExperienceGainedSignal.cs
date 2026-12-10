using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience
{
    public class ExperienceGainedSignal
    {
        public IExperienceSource Source { get; init; }
        public IHasExperience Target { get; init; }
        public float Amount { get; init; }

        /// <summary>
        /// World position the grant came from. Null grants update the bar immediately.
        /// </summary>
        public Vector3? Origin { get; init; }
    }
}

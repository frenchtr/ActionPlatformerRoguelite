using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Time
{
    /// <summary>
    /// Reasserts <see cref="TimeClock.Scale"/> in LateUpdate so the value is in place before
    /// the next frame's FixedUpdate reads <see cref="UnityEngine.Time.timeScale"/>.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    internal sealed class TimeScaleDriver : MonoBehaviour
    {
        private TimeClock clock;

        public void Bind(TimeClock clock)
        {
            this.clock = clock;
        }

        private void LateUpdate()
        {
            if (this.clock == null)
            {
                return;
            }

            UnityEngine.Time.timeScale = this.clock.Scale;
        }
    }
}

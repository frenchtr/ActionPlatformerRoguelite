using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Holds the cast in <see cref="AbilityState.Windup"/> before the active window.
    /// A duration of zero skips the phase.
    /// </summary>
    public sealed class TimedWindup : MonoBehaviour, IAbilityWindup
    {
        [SerializeField]
        private float duration;

        public float Duration => this.duration;

        public void SetDuration(float value)
        {
            this.duration = Mathf.Max(0f, value);
        }

        public void OnEnter(AbilityContext context)
        {
        }

        public void OnExit(AbilityContext context)
        {
        }
    }
}

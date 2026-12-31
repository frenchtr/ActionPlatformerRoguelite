using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Holds the cast out of <see cref="AbilityState.Idle"/> after delivery.
    /// That lock is the cadence when the cast has no separate cooldown cost.
    /// </summary>
    public sealed class TimedRecovery : MonoBehaviour, IAbilityRecovery
    {
        [SerializeField]
        private float duration = 0.23f;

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

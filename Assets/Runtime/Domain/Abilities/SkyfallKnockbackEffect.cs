using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Launches surviving Skyfall pulse targets away from the impact on a slower arc
    /// and interrupts their AI for the flight.
    /// </summary>
    public sealed class SkyfallKnockbackEffect : MonoBehaviour, IAbilityEffect
    {
        [SerializeField]
        private float knockDistance = 3.2f;

        [SerializeField]
        private float knockTime = 0.62f;

        [SerializeField]
        private float knockHeight = 1.45f;

        public float KnockDistance
        {
            get => this.knockDistance;
            set => this.knockDistance = Mathf.Max(0f, value);
        }

        public float KnockTime
        {
            get => this.knockTime;
            set => this.knockTime = Mathf.Max(0.05f, value);
        }

        public float KnockHeight
        {
            get => this.knockHeight;
            set => this.knockHeight = Mathf.Max(0f, value);
        }

        public void Apply(AbilityContext context)
        {
            if (context?.Targets == null)
            {
                return;
            }

            var origin = context.AimData.Origin;
            for (var i = 0; i < context.Targets.Count; i++)
            {
                var target = context.Targets[i];
                if (target?.Health == null || target.Health.Current.Value <= 0f)
                {
                    continue;
                }

                if (target is not Component component)
                {
                    continue;
                }

                var receiver = component.GetComponentInParent<SkyfallKnockbackReceiver>()
                    ?? component.gameObject.AddComponent<SkyfallKnockbackReceiver>();
                receiver.Begin(origin, this.knockDistance, this.knockTime, this.knockHeight);
            }
        }
    }
}

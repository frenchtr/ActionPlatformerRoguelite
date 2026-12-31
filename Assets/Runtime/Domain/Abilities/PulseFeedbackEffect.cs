using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    public sealed class PulseFeedbackEffect : MonoBehaviour, IAbilityEffect
    {
        [SerializeField]
        private Color pulseColor = new(0.35f, 0.85f, 1f, 0.55f);

        [SerializeField]
        private float pulseFeedbackDuration = 0.35f;

        public Color PulseColor
        {
            get => this.pulseColor;
            set => this.pulseColor = value;
        }

        public float PulseFeedbackDuration
        {
            get => this.pulseFeedbackDuration;
            set => this.pulseFeedbackDuration = Mathf.Max(0.05f, value);
        }

        public void Apply(AbilityContext context)
        {
            if (context == null)
            {
                return;
            }

            var aim = context.AimData;
            SignatureAbilityPulseFeedback.Play(
                aim.Origin,
                Mathf.Max(0.01f, aim.Radius),
                this.pulseColor,
                this.pulseFeedbackDuration);
        }
    }
}

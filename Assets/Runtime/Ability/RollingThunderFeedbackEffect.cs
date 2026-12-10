using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>
    /// One-shot flash of a Rolling Thunder segment. Lingering overlap queries do not replay it.
    /// </summary>
    public sealed class RollingThunderFeedbackEffect : MonoBehaviour, IAbilityEffect
    {
        [SerializeField]
        private Color burstColor = new(1f, 0.84f, 0.4f, 1f);

        [SerializeField]
        private float burstDuration = 0.16f;

        public Color BurstColor
        {
            get => this.burstColor;
            set => this.burstColor = value;
        }

        public float BurstDuration
        {
            get => this.burstDuration;
            set => this.burstDuration = Mathf.Max(0.05f, value);
        }

        public void Apply(AbilityContext context)
        {
            var delivery = this.GetComponent<RollingThunderDelivery>();
            if (delivery == null || !delivery.HasCurrentSegment || !delivery.CurrentSegmentJustSpawned)
            {
                return;
            }

            ForwardBurstFeedbackEffect.Play(
                delivery.CurrentCenter,
                delivery.CurrentSize,
                this.burstColor,
                this.burstDuration,
                "RollingThunderFeedback");
        }
    }
}

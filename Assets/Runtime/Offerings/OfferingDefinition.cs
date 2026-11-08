using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    [CreateAssetMenu(
        fileName = "Offering",
        menuName = "Action Platformer/Offerings/Offering")]
    public sealed class OfferingDefinition : ScriptableObject, IOffering, IHealingSource
    {
        [SerializeField]
        private string displayName;
        [SerializeField]
        [TextArea]
        private string description;
        [SerializeField]
        private Sprite icon;
        [SerializeField]
        private OfferingEffectType effectType;
        [SerializeField]
        private float amount = 25f;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public Sprite Icon => this.icon;

        public OfferingKind Kind => OfferingKind.Sustain;

        public OfferingEffectType EffectType => this.effectType;

        public float Amount => this.amount;

        public bool CanOffer(IOfferingHost host)
        {
            return host != null && host.TryGet<IHasHealth>(out _);
        }

        public void Apply(IOfferingHost host)
        {
            if (host == null || !host.TryGet<IHasHealth>(out var recipient) || recipient.Health == null)
            {
                return;
            }

            switch (this.effectType)
            {
                case OfferingEffectType.Heal:
                    recipient.Health.Heal(this, this.amount);
                    break;

                case OfferingEffectType.IncreaseMaximumHealth:
                    this.IncreaseMaximumHealth(recipient);
                    break;
            }
        }

        private void IncreaseMaximumHealth(IHasHealth recipient)
        {
            // Fully qualify: Runtime.Health is both a namespace and a type name.
            if (recipient.Health is not Runtime.Health.Health health)
            {
                return;
            }

            health.Maximum.Base += this.amount;
            health.Heal(this, this.amount);
        }
    }
}

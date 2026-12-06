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
        [SerializeField]
        private bool isUnique;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public Sprite Icon => this.icon;

        public OfferingKind Kind => OfferingKind.Sustain;

        public OfferingEffectType EffectType => this.effectType;

        public float Amount => this.amount;

        public bool CanOffer(IOfferingHost host)
        {
            if (host == null || !host.TryGet<IHasHealth>(out _))
            {
                return false;
            }

            return UniqueOfferingRules.Allows(this.isUnique, this, host);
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
                    UniqueOfferingRules.MarkTaken(this.isUnique, this, host);
                    break;

                case OfferingEffectType.IncreaseMaximumHealth:
                    if (this.IncreaseMaximumHealth(recipient))
                    {
                        UniqueOfferingRules.MarkTaken(this.isUnique, this, host);
                    }

                    break;
            }
        }

        private bool IncreaseMaximumHealth(IHasHealth recipient)
        {
            // Fully qualify: Runtime.Health is both a namespace and a type name.
            if (recipient.Health is not Runtime.Health.Health health)
            {
                return false;
            }

            health.Maximum.Base += this.amount;
            health.Heal(this, this.amount);
            return true;
        }
    }
}

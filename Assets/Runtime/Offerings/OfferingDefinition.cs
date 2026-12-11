using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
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
        private EffectTemplate[] effects;
        [SerializeField]
        private OfferingEffectType effectType;
        [SerializeField]
        private float amount = 25f;
        [SerializeField]
        private bool isUnique;
        [SerializeField]
        private BuildTag[] tags = System.Array.Empty<BuildTag>();
        [SerializeField]
        private OfferingPrerequisite[] prerequisites = System.Array.Empty<OfferingPrerequisite>();

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public Sprite Icon => this.icon;

        public OfferingKind Kind => OfferingKind.Sustain;

        public IReadOnlyList<EffectTemplate> Effects =>
            this.effects ?? System.Array.Empty<EffectTemplate>();

        public OfferingEffectType EffectType => this.effectType;

        public float Amount => this.amount;

        public IReadOnlyList<BuildTag> Tags => this.tags ?? System.Array.Empty<BuildTag>();

        public bool CanOffer(IOfferingHost host)
        {
            if (host == null
                || (!host.TryGet<IHasHealth>(out _) && !host.TryGet<IHasMana>(out _)))
            {
                return false;
            }

            return UniqueOfferingRules.Allows(this.isUnique, this, host)
                && OfferingPrerequisiteRules.Allows(this.prerequisites, host);
        }

        public void Apply(IOfferingHost host)
        {
            if (host == null)
            {
                return;
            }

            if (this.effects != null && this.effects.Length > 0)
            {
                EffectTemplate.InvokeAll(this.effects, new EffectSituation(host, this));
                UniqueOfferingRules.MarkTaken(this.isUnique, this, host);
                return;
            }

            if (!host.TryGet<IHasHealth>(out var recipient) || recipient.Health == null)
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

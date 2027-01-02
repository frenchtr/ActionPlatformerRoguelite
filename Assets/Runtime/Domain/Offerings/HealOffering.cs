using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings
{
    [CreateAssetMenu(
        fileName = "HealOffering",
        menuName = "Action Platformer/Offerings/Heal")]
    public sealed class HealOffering : ScriptableObject, IHealingSource, IEffectSource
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
        [SerializeField]
        private CardValueBinding[] bindings = System.Array.Empty<CardValueBinding>();

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public Sprite Icon => this.icon;

        public IReadOnlyList<EffectTemplate> Effects =>
            this.effects ?? System.Array.Empty<EffectTemplate>();

        public IReadOnlyList<CardValueBinding> Bindings =>
            this.bindings ?? System.Array.Empty<CardValueBinding>();

        public float Amount => this.amount;

        public IReadOnlyList<BuildTag> Tags => this.tags ?? System.Array.Empty<BuildTag>();

        public bool CanOffer(IRunHost host)
        {
            if (host == null || !host.TryGet<IHasHealth>(out _))
            {
                return false;
            }

            return UniqueHealRules.Allows(this.isUnique, this, host)
                && OfferingPrerequisiteRules.Allows(this.prerequisites, host);
        }

        public void Apply(IRunHost host)
        {
            if (host == null)
            {
                return;
            }

            if (this.effects != null && this.effects.Length > 0)
            {
                new EffectsGrants().Apply(
                    this.effects,
                    EffectPayloads.From(EffectHosts.ForRunHost(host), this));
                UniqueHealRules.MarkTaken(this.isUnique, this, host);
                return;
            }

            if (this.effectType != OfferingEffectType.Heal)
            {
                return;
            }

            if (!host.TryGet<IHasHealth>(out var recipient) || recipient.Health == null)
            {
                return;
            }

            recipient.Health.Heal(this, this.amount);
            UniqueHealRules.MarkTaken(this.isUnique, this, host);
        }
    }
}

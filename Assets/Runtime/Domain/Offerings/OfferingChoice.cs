using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings
{
    /// <summary>
    /// One card in the offering window. It presents either a boon or a heal.
    /// </summary>
    public sealed class OfferingChoice
    {
        private OfferingChoice(IBoon boon, HealOffering heal, int offerRank, float weight)
        {
            this.Boon = boon;
            this.Heal = heal;
            this.OfferRank = offerRank;
            this.Weight = weight < 0f ? 0f : weight;
        }

        public IBoon Boon { get; }

        public HealOffering Heal { get; }

        public int OfferRank { get; }

        public float Weight { get; }

        public bool IsHeal => this.Heal != null;

        public bool IsBoon => this.Boon != null;

        public string DisplayName =>
            this.IsHeal
                ? this.Heal.DisplayName
                : this.Boon != null ? this.Boon.DisplayName : string.Empty;

        public string Description =>
            this.IsHeal
                ? this.Heal.Description
                : this.Boon != null ? this.Boon.DescribeRank(this.OfferRank) : string.Empty;

        public Sprite Icon =>
            this.IsHeal ? this.Heal.Icon : this.Boon != null ? this.Boon.Icon : null;

        public IReadOnlyList<BuildTag> Tags
        {
            get
            {
                if (this.IsHeal)
                {
                    return this.Heal.Tags;
                }

                return this.Boon != null ? this.Boon.Tags : System.Array.Empty<BuildTag>();
            }
        }

        public Object Asset => (Object)this.Heal ?? this.Boon as Object;

        public static OfferingChoice FromBoon(IBoon boon)
        {
            return FromBoon(boon, 0);
        }

        public static OfferingChoice FromBoon(IBoon boon, int offerRank)
        {
            return FromBoon(boon, offerRank, 1f);
        }

        public static OfferingChoice FromBoon(IBoon boon, int offerRank, float weight)
        {
            return boon == null ? null : new OfferingChoice(boon, null, offerRank, weight);
        }

        public static OfferingChoice FromHeal(HealOffering heal)
        {
            return heal == null ? null : new OfferingChoice(null, heal, 0, 1f);
        }

        public bool CanOffer(IRunHost host)
        {
            if (this.IsHeal)
            {
                return this.Heal.CanOffer(host);
            }

            return this.Boon != null && this.Boon.CanApply(host);
        }

        public void Apply(IRunHost host)
        {
            if (this.IsHeal)
            {
                this.Heal.Apply(host);
                return;
            }

            this.Boon?.Apply(host);
        }
    }
}

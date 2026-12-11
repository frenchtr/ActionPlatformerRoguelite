using TravisRFrench.ActionPlatformerRoguelite.Runtime.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    [CreateAssetMenu(
        fileName = "OwnsOfferingPrerequisite",
        menuName = "Action Platformer/Offerings/Prerequisites/Owns Offering")]
    public sealed class OwnsOfferingPrerequisite : OfferingPrerequisite
    {
        [SerializeField]
        private ScriptableObject required;

        public override bool IsMet(IOfferingHost host)
        {
            if (host == null || this.required is not IOffering offering)
            {
                return false;
            }

            if (offering is IRelic relic)
            {
                return host.TryGet<IRelicInventory>(out var inventory) && inventory.Owns(relic);
            }

            if (offering is IEvolution evolution)
            {
                return host.TryGet<IEvolutionState>(out var evolutions) && evolutions.Owns(evolution.Id);
            }

            return host.TryGet<ITakenOfferings>(out var taken) && taken.Contains(offering);
        }
    }
}

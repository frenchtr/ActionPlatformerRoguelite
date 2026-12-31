using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings
{
    [CreateAssetMenu(
        fileName = "OwnsPrerequisite",
        menuName = "Action Platformer/Offerings/Prerequisites/Owns")]
    public sealed class OwnsPrerequisite : OfferingPrerequisite
    {
        [SerializeField]
        private ScriptableObject required;

        public ScriptableObject Required => this.required;

        public override bool IsMet(IRunHost host)
        {
            if (host == null || this.required == null)
            {
                return false;
            }

            if (this.required is IRelic relic)
            {
                return host.TryGet<IRelicInventory>(out var inventory) && inventory.Owns(relic);
            }

            if (this.required is IEvolution evolution)
            {
                return host.TryGet<IEvolutionState>(out var evolutions) && evolutions.Owns(evolution.Id);
            }

            if (this.required is IBoon boon)
            {
                return host.TryGet<ITakenBoons>(out var taken) && taken.Contains(boon);
            }

            if (this.required is HealOffering heal)
            {
                return host.TryGet<ITakenHeals>(out var taken) && taken.Contains(heal);
            }

            return false;
        }
    }
}

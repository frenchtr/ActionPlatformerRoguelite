using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions
{
    [CreateAssetMenu(
        fileName = "Evolution",
        menuName = "Action Platformer/Evolutions/Evolution")]
    public sealed class EvolutionDefinition : ScriptableObject, IEvolution, IBoon, IOfferingPrerequisites
    {
        [SerializeField]
        private string id;
        [SerializeField]
        private string displayName;
        [SerializeField]
        [TextArea]
        private string description;
        [SerializeField]
        [TextArea]
        private string flavorText;
        [SerializeField]
        private Sprite icon;
        [SerializeField]
        private EvolutionTarget target = EvolutionTarget.Weapon;
        [SerializeField]
        private string requiredRelicId;
        [SerializeField]
        private EffectTemplate[] effects;
        [SerializeField]
        private BoonRarity rarity = BoonRarity.Epic;
        [SerializeField]
        private BuildTag[] tags = System.Array.Empty<BuildTag>();
        [SerializeField]
        private OfferingPrerequisite[] prerequisites = System.Array.Empty<OfferingPrerequisite>();

        public string Id => string.IsNullOrEmpty(this.id) ? this.name : this.id;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public string FlavorText => this.flavorText ?? string.Empty;

        public Sprite Icon => this.icon;

        public BoonKind Kind => BoonKind.Evolve;

        public BoonRarity Rarity => this.rarity;

        public int RankCap => 1;

        public EvolutionTarget Target => this.target;

        public string RequiredRelicId => this.requiredRelicId;

        public IReadOnlyList<EffectTemplate> Effects =>
            this.effects ?? System.Array.Empty<EffectTemplate>();

        public IReadOnlyList<BuildTag> Tags => this.tags ?? System.Array.Empty<BuildTag>();

        public OfferingPrerequisite[] Prerequisites =>
            this.prerequisites ?? System.Array.Empty<OfferingPrerequisite>();

        public bool CanApply(IRunHost host)
        {
            return this.IsEligible(host);
        }

        public bool IsEligible(IRunHost host)
        {
            if (host == null)
            {
                return false;
            }

            if (!host.TryGet<IEvolutionState>(out var evolutionState) || evolutionState.Owns(this.Id))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(this.requiredRelicId))
            {
                if (!host.TryGet<IRelicInventory>(out var inventory)
                    || !OwnsRelicId(inventory, this.requiredRelicId))
                {
                    return false;
                }
            }

            if (!OfferingPrerequisiteRules.Allows(this.prerequisites, host))
            {
                return false;
            }

            return this.target switch
            {
                EvolutionTarget.Weapon => host.TryGet<IWeaponLoadout>(out var weapon) && !weapon.IsEvolved,
                EvolutionTarget.Ability => host.TryGet<IAbilityLoadout>(out var ability) && !ability.IsEvolved,
                _ => false,
            };
        }

        public void Apply(IRunHost host)
        {
            this.ApplyEvolution(host);
        }

        private void ApplyEvolution(IRunHost host)
        {
            if (!this.IsEligible(host))
            {
                return;
            }

            if (!host.TryGet<IEvolutionState>(out var evolutionState) || !evolutionState.TryAcquire(this.Id))
            {
                return;
            }

            ContentEffectContexts.Apply(this.effects, host, this);

            switch (this.target)
            {
                case EvolutionTarget.Weapon:
                    if (host.TryGet<IWeaponLoadout>(out var weapon))
                    {
                        weapon.Evolve(0f);
                    }

                    break;

                case EvolutionTarget.Ability:
                    if (host.TryGet<IAbilityLoadout>(out var ability))
                    {
                        ability.Evolve(0f);
                    }

                    break;
            }
        }

        private static bool OwnsRelicId(IRelicInventory inventory, string relicId)
        {
            if (inventory == null)
            {
                return false;
            }

            for (var i = 0; i < inventory.Relics.Count; i++)
            {
                var relic = inventory.Relics[i];
                if (relic != null && relic.Id == relicId)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Offerings
{
    [CreateAssetMenu(
        fileName = "EquippedAbilityPrerequisite",
        menuName = "Action Platformer/Offerings/Prerequisites/Equipped Ability")]
    public sealed class EquippedAbilityPrerequisite : OfferingPrerequisite
    {
        [SerializeField]
        private string abilityId;

        public string AbilityId => this.abilityId;

        public override bool IsMet(IRunHost host)
        {
            if (host == null || string.IsNullOrEmpty(this.abilityId))
            {
                return false;
            }

            if (!host.TryGet<IHasEquippedAbility>(out var equipped) || equipped == null)
            {
                return false;
            }

            return string.Equals(
                SignatureAbilityIds.Normalize(equipped.EquippedAbilityId),
                SignatureAbilityIds.Normalize(this.abilityId),
                System.StringComparison.Ordinal);
        }
    }
}

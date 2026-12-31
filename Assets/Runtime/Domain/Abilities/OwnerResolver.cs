using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>Resolves a single target: the ability owner.</summary>
    public sealed class OwnerResolver : MonoBehaviour, IAbilityTargetResolver
    {
        public void Resolve(AbilityContext context)
        {
            if (context == null)
            {
                return;
            }

            context.Targets.Clear();
            if (context.Owner == null)
            {
                return;
            }

            var self = context.Owner.GetComponent<IHasHealth>()
                ?? context.Owner.GetComponentInParent<IHasHealth>();
            if (self != null && !context.ExcludedTargets.Contains(self))
            {
                context.Targets.Add(self);
            }
        }
    }
}

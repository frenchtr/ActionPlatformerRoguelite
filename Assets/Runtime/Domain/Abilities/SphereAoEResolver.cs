using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>Overlap sphere at <see cref="AimData.Origin"/> with filter, smart sort, and cap.</summary>
    public sealed class SphereAoEResolver : MonoBehaviour, IAbilityTargetResolver
    {
        private static readonly Collider[] HitBuffer = new Collider[32];

        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        private bool skipSelf = true;

        [SerializeField]
        private TargetSortMode sortMode = TargetSortMode.None;

        [SerializeField]
        private int maxTargets = -1;

        public LayerMask HitMask
        {
            get => this.hitMask;
            set => this.hitMask = value;
        }

        public bool SkipSelf
        {
            get => this.skipSelf;
            set => this.skipSelf = value;
        }

        public TargetSortMode SortMode
        {
            get => this.sortMode;
            set => this.sortMode = value;
        }

        public int MaxTargets
        {
            get => this.maxTargets;
            set => this.maxTargets = value;
        }

        public void Resolve(AbilityContext context)
        {
            if (context == null)
            {
                return;
            }

            context.Targets.Clear();
            var aim = context.AimData;
            var radius = Mathf.Max(0f, aim.Radius);
            var hitCount = Physics.OverlapSphereNonAlloc(
                aim.Origin,
                radius,
                HitBuffer,
                this.hitMask,
                QueryTriggerInteraction.Ignore);

            IHasHealth self = null;
            if (this.skipSelf && context.Owner != null)
            {
                self = context.Owner.GetComponent<IHasHealth>()
                    ?? context.Owner.GetComponentInParent<IHasHealth>();
            }

            var seen = new HashSet<IHasHealth>();
            for (var i = 0; i < hitCount; i++)
            {
                var hit = HitBuffer[i];
                if (hit == null)
                {
                    continue;
                }

                var target = hit.GetComponentInParent<IHasHealth>();
                if (target == null
                    || !seen.Add(target)
                    || (self != null && ReferenceEquals(target, self))
                    || context.ExcludedTargets.Contains(target))
                {
                    continue;
                }

                context.Targets.Add(target);
            }

            TargetResolveUtility.Sort(context.Targets, aim, this.sortMode);
            if (this.maxTargets >= 0)
            {
                TargetResolveUtility.Cap(context.Targets, this.maxTargets);
            }
        }
    }
}

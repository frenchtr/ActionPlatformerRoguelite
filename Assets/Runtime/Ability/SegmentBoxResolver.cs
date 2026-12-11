using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>
    /// Overlap box at <see cref="RollingThunderDelivery"/>'s current segment.
    /// The box keeps its authored size. It does not stretch back to the owner.
    /// </summary>
    public sealed class SegmentBoxResolver : MonoBehaviour, IAbilityTargetResolver
    {
        private static readonly Collider[] HitBuffer = new Collider[32];

        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        private bool skipSelf = true;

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

        public void Resolve(AbilityContext context)
        {
            if (context == null)
            {
                return;
            }

            context.Targets.Clear();
            var delivery = this.GetComponent<RollingThunderDelivery>();
            if (delivery == null || !delivery.HasCurrentSegment)
            {
                return;
            }

            var center = delivery.CurrentCenter;
            var half = delivery.CurrentSize * 0.5f;
            half.x = Mathf.Max(0.05f, half.x);
            half.y = Mathf.Max(0.05f, half.y);
            half.z = Mathf.Max(0.05f, half.z);

            var hitCount = Physics.OverlapBoxNonAlloc(
                center,
                half,
                HitBuffer,
                Quaternion.identity,
                this.hitMask,
                QueryTriggerInteraction.Ignore);

            var owner = context.Owner;
            IHasHealth self = null;
            if (this.skipSelf && owner != null)
            {
                self = owner.GetComponent<IHasHealth>()
                    ?? owner.GetComponentInParent<IHasHealth>();
            }

            var seen = new HashSet<IHasHealth>();
            for (var i = 0; i < hitCount; i++)
            {
                var hit = HitBuffer[i];
                HitBuffer[i] = null;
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
        }
    }
}

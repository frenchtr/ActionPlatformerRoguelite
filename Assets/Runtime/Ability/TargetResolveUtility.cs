using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    public static class TargetResolveUtility
    {
        public static void Sort(List<IHasHealth> targets, AimData aim, TargetSortMode mode)
        {
            if (targets == null || targets.Count <= 1 || mode == TargetSortMode.None)
            {
                return;
            }

            switch (mode)
            {
                case TargetSortMode.ClosestToAimOrigin:
                    targets.Sort((a, b) =>
                        DistanceSq(a, aim.Origin).CompareTo(DistanceSq(b, aim.Origin)));
                    break;
                case TargetSortMode.LowestHealthFraction:
                    targets.Sort((a, b) => HealthFraction(a).CompareTo(HealthFraction(b)));
                    break;
                case TargetSortMode.HighestMissingHealth:
                    targets.Sort((a, b) => MissingHealth(b).CompareTo(MissingHealth(a)));
                    break;
                case TargetSortMode.LowestAbsoluteHealth:
                    targets.Sort((a, b) => CurrentHealth(a).CompareTo(CurrentHealth(b)));
                    break;
                case TargetSortMode.Random:
                    for (var i = targets.Count - 1; i > 0; i--)
                    {
                        var j = Random.Range(0, i + 1);
                        (targets[i], targets[j]) = (targets[j], targets[i]);
                    }

                    break;
            }
        }

        public static void Cap(List<IHasHealth> targets, int maxTargets)
        {
            if (targets == null || maxTargets < 0 || targets.Count <= maxTargets)
            {
                return;
            }

            targets.RemoveRange(maxTargets, targets.Count - maxTargets);
        }

        private static float DistanceSq(IHasHealth target, Vector3 origin)
        {
            if (target is MonoBehaviour behaviour)
            {
                return (behaviour.transform.position - origin).sqrMagnitude;
            }

            return float.MaxValue;
        }

        private static float HealthFraction(IHasHealth target)
        {
            if (target?.Health == null)
            {
                return 1f;
            }

            var max = target.Health.Maximum.Value;
            if (max <= 0f)
            {
                return 1f;
            }

            return target.Health.Current.Value / max;
        }

        private static float MissingHealth(IHasHealth target)
        {
            if (target?.Health == null)
            {
                return 0f;
            }

            return Mathf.Max(0f, target.Health.Maximum.Value - target.Health.Current.Value);
        }

        private static float CurrentHealth(IHasHealth target)
        {
            return target?.Health?.Current.Value ?? 0f;
        }
    }
}

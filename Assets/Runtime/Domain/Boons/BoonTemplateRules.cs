using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Offer and grant rules for a boon template. Rank lives on the runtime instance.
    /// </summary>
    public static class BoonTemplateRules
    {
        public static bool CanApply(IBoonTemplate template, IRunHost host)
        {
            if (template == null || host == null || !HasCapability(template, host))
            {
                return false;
            }

            if (IsAtCap(template, host))
            {
                return false;
            }

            var asBoon = template as IBoon;
            return UniqueBoonRules.Allows(template.IsUnique, asBoon, host)
                && OfferingPrerequisiteRules.Allows(template.Prerequisites, host)
                && BoonOfferRules.Allows(
                    host,
                    asBoon,
                    template.MaxStacks,
                    template.WeaponFilter,
                    template.RequiresBoonId,
                    template.RequiresVerb,
                    ToArray(template.ExcludedIds));
        }

        public static void NoteGranted(IBoonTemplate template, IRunHost host)
        {
            if (template == null || host == null)
            {
                return;
            }

            if (host.TryGet<IBoonInstances>(out var instances))
            {
                instances.Grant(template);
            }

            UniqueBoonRules.MarkTaken(template.IsUnique, template as IBoon, host);
            BoonOfferRules.Note(host, template as IBoon, template.MaxStacks);
        }

        public static int CurrentRank(IBoonTemplate template, IRunHost host)
        {
            if (template == null || host == null)
            {
                return 0;
            }

            if (host.TryGet<IBoonInstances>(out var instances))
            {
                var rank = instances.Rank(template);
                if (rank > 0)
                {
                    return rank;
                }
            }

            return BoonOfferRules.StackCount(host, template as IBoon);
        }

        private static bool IsAtCap(IBoonTemplate template, IRunHost host)
        {
            var cap = template.RankCap;
            if (cap <= 0)
            {
                return false;
            }

            return CurrentRank(template, host) >= cap;
        }

        private static bool HasCapability(IBoonTemplate template, IRunHost host)
        {
            switch (template.Kind)
            {
                case BoonKind.AbilityUpgrade:
                    return host.TryGet<IAbilityLoadout>(out _);
                case BoonKind.WeaponUpgrade:
                    return host.TryGet<IWeaponLoadout>(out _);
                default:
                    return true;
            }
        }

        private static string[] ToArray(System.Collections.Generic.IReadOnlyList<string> values)
        {
            if (values == null || values.Count == 0)
            {
                return System.Array.Empty<string>();
            }

            var copy = new string[values.Count];
            for (var i = 0; i < values.Count; i++)
            {
                copy[i] = values[i];
            }

            return copy;
        }
    }
}

using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    public static class UniqueHealRules
    {
        public static bool Allows(bool isUnique, HealOffering heal, IRunHost host)
        {
            if (!isUnique || heal == null)
            {
                return true;
            }

            if (host == null || !host.TryGet<ITakenHeals>(out var taken))
            {
                return true;
            }

            return !taken.Contains(heal);
        }

        public static void MarkTaken(bool isUnique, HealOffering heal, IRunHost host)
        {
            if (!isUnique || heal == null || host == null)
            {
                return;
            }

            if (host.TryGet<ITakenHeals>(out var taken))
            {
                taken.Mark(heal);
            }
        }
    }
}

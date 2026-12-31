using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    public static class UniqueBoonRules
    {
        public static bool Allows(bool isUnique, IBoon boon, IRunHost host)
        {
            if (!isUnique || boon == null)
            {
                return true;
            }

            if (host == null || !host.TryGet<ITakenBoons>(out var taken))
            {
                return true;
            }

            return !taken.Contains(boon);
        }

        public static void MarkTaken(bool isUnique, IBoon boon, IRunHost host)
        {
            if (!isUnique || boon == null || host == null)
            {
                return;
            }

            if (host.TryGet<ITakenBoons>(out var taken))
            {
                taken.Mark(boon);
            }
        }
    }
}

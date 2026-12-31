using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings
{
    public static class OfferingPrerequisiteRules
    {
        public static bool Allows(OfferingPrerequisite[] prerequisites, IRunHost host)
        {
            if (prerequisites == null || prerequisites.Length == 0)
            {
                return true;
            }

            for (var i = 0; i < prerequisites.Length; i++)
            {
                var prerequisite = prerequisites[i];
                if (prerequisite == null)
                {
                    continue;
                }

                if (host == null || !prerequisite.IsMet(host))
                {
                    return false;
                }
            }

            return true;
        }
    }
}

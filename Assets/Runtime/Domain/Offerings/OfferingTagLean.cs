using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings
{
    /// <summary>
    /// The one Build Tag leaning rule. A card leans when it carries a leaned tag and
    /// carries no dropped tag.
    /// </summary>
    public static class OfferingTagLean
    {
        public static bool Leans(IBoon boon, IDraftSympathy sympathy)
        {
            return boon != null && Leans(boon.Tags, sympathy);
        }

        public static bool Leans(IReadOnlyList<BuildTag> tags, IDraftSympathy sympathy)
        {
            if (tags == null || sympathy == null || !sympathy.IsArmed)
            {
                return false;
            }

            var lean = sympathy.LeanToward;
            var drop = sympathy.Drop;
            if (lean == null || lean.Count == 0)
            {
                return false;
            }

            if (ContainsAny(tags, drop))
            {
                return false;
            }

            return ContainsAny(tags, lean);
        }

        private static bool ContainsAny(IReadOnlyList<BuildTag> owned, IReadOnlyList<BuildTag> wanted)
        {
            if (owned == null || wanted == null)
            {
                return false;
            }

            for (var i = 0; i < owned.Count; i++)
            {
                for (var j = 0; j < wanted.Count; j++)
                {
                    if (owned[i] == wanted[j])
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}

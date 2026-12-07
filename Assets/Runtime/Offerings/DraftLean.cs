using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public static class DraftLean
    {
        public static bool TryDraw(
            IReadOnlyList<IOffering> candidates,
            IReadOnlyList<BuildTag> leanToward,
            IReadOnlyList<BuildTag> drop,
            int count,
            Random random,
            out IReadOnlyList<IOffering> drawn)
        {
            drawn = Array.Empty<IOffering>();
            if (count <= 0
                || candidates == null
                || random == null
                || leanToward == null
                || leanToward.Count == 0)
            {
                return false;
            }

            var support = new List<IOffering>();
            var wild = new List<IOffering>();
            for (var i = 0; i < candidates.Count; i++)
            {
                var offering = candidates[i];
                if (offering == null || HasAny(offering, drop))
                {
                    continue;
                }

                if (HasAny(offering, leanToward))
                {
                    support.Add(offering);
                }
                else
                {
                    wild.Add(offering);
                }
            }

            if (support.Count == 0 || wild.Count == 0 || support.Count + wild.Count < count)
            {
                return false;
            }

            var supportPick = support[random.Next(support.Count)];
            var wildPick = wild[random.Next(wild.Count)];
            var remainder = new List<IOffering>(support.Count + wild.Count - 2);
            for (var i = 0; i < support.Count; i++)
            {
                if (!ReferenceEquals(support[i], supportPick))
                {
                    remainder.Add(support[i]);
                }
            }

            for (var i = 0; i < wild.Count; i++)
            {
                if (!ReferenceEquals(wild[i], wildPick))
                {
                    remainder.Add(wild[i]);
                }
            }

            var result = new IOffering[count];
            result[0] = supportPick;
            result[1] = wildPick;
            for (var i = 2; i < count; i++)
            {
                var index = random.Next(remainder.Count);
                result[i] = remainder[index];
                remainder.RemoveAt(index);
            }

            for (var i = 0; i < result.Length; i++)
            {
                var swap = random.Next(i, result.Length);
                (result[i], result[swap]) = (result[swap], result[i]);
            }

            drawn = result;
            return true;
        }

        private static bool HasAny(IOffering offering, IReadOnlyList<BuildTag> tags)
        {
            if (tags == null || tags.Count == 0)
            {
                return false;
            }

            var owned = offering.Tags;
            if (owned == null)
            {
                return false;
            }

            for (var i = 0; i < owned.Count; i++)
            {
                for (var j = 0; j < tags.Count; j++)
                {
                    if (owned[i] == tags[j])
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}

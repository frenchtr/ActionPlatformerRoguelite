using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public static class DraftLean
    {
        public static bool TryDraw(
            IReadOnlyList<OfferingChoice> candidates,
            IReadOnlyList<BuildTag> leanToward,
            IReadOnlyList<BuildTag> drop,
            int count,
            Random random,
            out IReadOnlyList<OfferingChoice> drawn)
        {
            drawn = Array.Empty<OfferingChoice>();
            if (count <= 0
                || candidates == null
                || random == null
                || leanToward == null
                || leanToward.Count == 0)
            {
                return false;
            }

            var support = new List<OfferingChoice>();
            var wild = new List<OfferingChoice>();
            for (var i = 0; i < candidates.Count; i++)
            {
                var choice = candidates[i];
                if (choice == null || HasAny(choice, drop))
                {
                    continue;
                }

                if (HasAny(choice, leanToward))
                {
                    support.Add(choice);
                }
                else
                {
                    wild.Add(choice);
                }
            }

            if (support.Count == 0 || wild.Count == 0 || support.Count + wild.Count < count)
            {
                return false;
            }

            var supportPick = support[random.Next(support.Count)];
            var wildPick = wild[random.Next(wild.Count)];
            var remainder = new List<OfferingChoice>(support.Count + wild.Count - 2);
            for (var i = 0; i < support.Count; i++)
            {
                if (!SameAsset(support[i], supportPick))
                {
                    remainder.Add(support[i]);
                }
            }

            for (var i = 0; i < wild.Count; i++)
            {
                if (!SameAsset(wild[i], wildPick))
                {
                    remainder.Add(wild[i]);
                }
            }

            var result = new OfferingChoice[count];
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

        private static bool SameAsset(OfferingChoice left, OfferingChoice right)
        {
            return left != null && right != null && ReferenceEquals(left.Asset, right.Asset);
        }

        private static bool HasAny(OfferingChoice choice, IReadOnlyList<BuildTag> tags)
        {
            if (choice == null || tags == null || tags.Count == 0)
            {
                return false;
            }

            var owned = choice.Tags;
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

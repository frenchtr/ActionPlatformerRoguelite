using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Stats
{
    /// <summary>
    /// Identity lookup for the authored Bleed keyword asset.
    /// </summary>
    public static class Keywords
    {
        private static Keyword bleed;

        public static IKeyword Bleed => Load(ref bleed, "Bleed");

        public static bool Same(IKeyword left, IKeyword right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }

            return left is Object leftObject
                && right is Object rightObject
                && leftObject == rightObject;
        }

        private static Keyword Load(ref Keyword cached, string resourceName)
        {
            if (cached != null)
            {
                return cached;
            }

            cached = Resources.Load<Keyword>(resourceName);
            return cached;
        }
    }
}

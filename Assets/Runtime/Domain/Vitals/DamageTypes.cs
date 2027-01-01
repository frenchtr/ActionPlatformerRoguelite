using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals
{
    /// <summary>
    /// Identity lookup for the authored Physical and Fire damage type assets.
    /// Untagged damage resolves to Physical.
    /// </summary>
    public static class DamageTypes
    {
        private static DamageType physical;
        private static DamageType fire;

        public static IDamageType Physical => Load(ref physical, "Physical");

        public static IDamageType Fire => Load(ref fire, "Fire");

        public static IDamageType Resolve(IDamageType type)
        {
            return type ?? Physical;
        }

        private static DamageType Load(ref DamageType cached, string resourceName)
        {
            if (cached != null)
            {
                return cached;
            }

            cached = Resources.Load<DamageType>(resourceName);
            return cached;
        }
    }
}

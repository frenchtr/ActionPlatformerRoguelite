using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype
{
    /// <summary>
    /// PROTOTYPE damage seam. Burst is untyped until Solar exists as a Damage Type.
    /// Swap <see cref="BurstType"/> to the Solar asset; leave Umbral as the counterpart.
    /// </summary>
    public static class PrototypeSmiteDamage
    {
        public const float BaselineBurst = 42f;

        public const float BurstPerExtraStack = 30f;

        /// <summary>
        /// Null keeps the current untyped path. Replace with Solar when that Damage Type lands.
        /// </summary>
        public static IDamageType BurstType => null;

        public static float BurstForStacks(int stacks)
        {
            if (stacks <= 0)
            {
                return 0f;
            }

            return BaselineBurst + (BurstPerExtraStack * (stacks - 1));
        }
    }
}

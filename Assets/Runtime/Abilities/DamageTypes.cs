using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    public sealed class PhysicalDamageType : IDamageType
    {
        public static PhysicalDamageType Instance { get; } = new();

        private PhysicalDamageType()
        {
        }
    }

    public sealed class FireDamageType : IDamageType
    {
        public static FireDamageType Instance { get; } = new();

        private FireDamageType()
        {
        }
    }
}

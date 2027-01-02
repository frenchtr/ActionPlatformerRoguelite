using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals
{
    /// <summary>
    /// Authored damage type. Identity is the asset reference.
    /// Untagged damage uses <see cref="None"/>.
    /// </summary>
    [CreateAssetMenu(
        fileName = "DamageType",
        menuName = "Action Platformer/Vitals/Damage Type")]
    public sealed class DamageType : ScriptableObject, IDamageType
    {
        /// <summary>
        /// Null object for untagged damage. Not an authored Physical or Fire asset.
        /// </summary>
        public static readonly IDamageType None = new NoneDamageType();

        private sealed class NoneDamageType : IDamageType
        {
        }
    }
}

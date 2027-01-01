using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals
{
    /// <summary>
    /// Authored damage type. Identity is the asset reference.
    /// </summary>
    [CreateAssetMenu(
        fileName = "DamageType",
        menuName = "Action Platformer/Vitals/Damage Type")]
    public sealed class DamageType : ScriptableObject, IDamageType
    {
    }
}

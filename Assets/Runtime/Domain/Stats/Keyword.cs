using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Stats
{
    /// <summary>
    /// Authored keyword. Identity is the asset reference.
    /// </summary>
    [CreateAssetMenu(
        fileName = "Keyword",
        menuName = "Action Platformer/Stats/Keyword")]
    public sealed class Keyword : ScriptableObject, IKeyword
    {
    }
}

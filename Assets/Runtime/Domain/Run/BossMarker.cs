using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Run
{
    /// <summary>
    /// Marks an entity as the run boss. Killing it ends the run as a victory.
    /// </summary>
    public sealed class BossMarker : MonoBehaviour, IBoss
    {
    }
}

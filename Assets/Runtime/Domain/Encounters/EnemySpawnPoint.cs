using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// A candidate place one enemy can spawn. A wave uses at most
    /// <see cref="WaveSpawnLayout.MaxUsePercent"/> percent of these points.
    /// Keep points about <see cref="WaveSpawnLayout.DefaultMinSpacing"/> apart so capsules do not overlap,
    /// and place enough that a full wave still leaves points empty.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Action Roguelite/Enemy Spawn Point")]
    public sealed class EnemySpawnPoint : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("A candidate place one enemy can spawn. A wave uses at most 60% of the points in the room. Keep points about 1.25 apart, and leave enough that a full wave does not fill every point.")]
        private bool drawGizmo = true;

        private void OnDrawGizmos()
        {
            if (!this.drawGizmo)
            {
                return;
            }

            var origin = this.transform.position;
            Gizmos.color = new Color(0.95f, 0.45f, 0.15f, 0.9f);
            Gizmos.DrawWireSphere(origin, 0.35f);
            Gizmos.DrawLine(origin, origin + Vector3.up);
        }
    }
}

using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// A candidate place one enemy can spawn. A wave picks a random subset of these points.
    /// Keep points about <see cref="WaveSpawnLayout.DefaultMinSpacing"/> apart so capsules do not overlap,
    /// and place more points than the largest wave.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Action Roguelite/Enemy Spawn Point")]
    public sealed class EnemySpawnPoint : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("A candidate place one enemy can spawn. A wave picks a random subset. Keep points about 1.25 apart, and place more points than the largest wave.")]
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

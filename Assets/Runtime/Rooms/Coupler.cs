using System.Linq;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Snap / adjacency point on a <see cref="LevelModule"/>.
    /// <see cref="Module"/> is the module that owns this coupler.
    /// Gameplay adjacency uses <see cref="LevelModule.LinkedNext"/> / <see cref="LevelModule.LinkedPrevious"/>.
    /// Nearest-coupler scan is editor gizmo aid only.
    /// </summary>
    public class Coupler : MonoBehaviour
    {
        public LevelModule Module { get; private set; }

        public Vector3 Position => this.transform.position;

        public void SetModule(LevelModule module)
        {
            this.Module = module;
        }

        /// <summary>
        /// Editor/gizmo helper: closest other coupler by distance. Not used for gameplay adjacency.
        /// </summary>
        public Coupler GetNearestOtherCoupler()
        {
            return FindObjectsByType<Coupler>()
                .Where(other => other != null && other != this)
                .OrderBy(other => Vector3.Distance(this.Position, other.Position))
                .FirstOrDefault();
        }

        /// <summary>Legacy name kept for call sites / gizmos.</summary>
        public Coupler GetNearestOtherConnector() => this.GetNearestOtherCoupler();

        private void OnDrawGizmosSelected()
        {
            var nearestOther = this.GetNearestOtherCoupler();
            if (nearestOther == null)
            {
                return;
            }

            Gizmos.color = Color.red;
            Gizmos.DrawLine(this.Position, nearestOther.Position);
        }
    }
}

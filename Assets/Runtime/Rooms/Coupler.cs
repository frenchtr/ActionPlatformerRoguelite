using System.Linq;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Snap / adjacency point on a <see cref="LevelModule"/>.
    /// <see cref="Module"/> is the module that owns this coupler.
    /// Across additive scenes, the paired module is
    /// <c>GetNearestOtherCoupler()?.Module</c> after placement.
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
        /// Finds the closest coupler that is not this one (typically the mate in an adjacent scene).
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

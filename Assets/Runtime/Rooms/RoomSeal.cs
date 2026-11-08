using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Blocks or opens a passage by enabling/disabling configured blockers.
    /// </summary>
    public class RoomSeal : MonoBehaviour
    {
        [SerializeField]
        private GameObject[] blockers = System.Array.Empty<GameObject>();

        [SerializeField]
        private Collider[] blockerColliders = System.Array.Empty<Collider>();

        public bool IsSealed { get; private set; } = true;

        public void SetSealed(bool sealedState)
        {
            this.IsSealed = sealedState;

            for (var i = 0; i < this.blockers.Length; i++)
            {
                var blocker = this.blockers[i];
                if (blocker != null)
                {
                    blocker.SetActive(sealedState);
                }
            }

            for (var i = 0; i < this.blockerColliders.Length; i++)
            {
                var collider = this.blockerColliders[i];
                if (collider != null)
                {
                    collider.enabled = sealedState;
                }
            }
        }
    }
}

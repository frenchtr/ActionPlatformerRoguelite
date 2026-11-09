using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Chainable level chunk. Owns next/previous <see cref="Coupler"/>s.
    /// Cross-scene neighbours are resolved by nearest-coupler lookup after modules are snapped.
    /// </summary>
    public class LevelModule : MonoBehaviour
    {
        [Header("Couplers")]
        [SerializeField]
        private Coupler next;

        [SerializeField]
        private Coupler previous;

        public Coupler NextCoupler => this.next;

        public Coupler PreviousCoupler => this.previous;

        /// <summary>
        /// Module whose previous coupler was snapped onto this module's next coupler
        /// (nearest other coupler at <see cref="NextCoupler"/>).
        /// </summary>
        public LevelModule GetNextModule()
        {
            return this.next != null ? this.next.GetNearestOtherCoupler()?.Module : null;
        }

        /// <summary>
        /// Module whose next coupler was snapped onto this module's previous coupler.
        /// </summary>
        public LevelModule GetPreviousModule()
        {
            return this.previous != null ? this.previous.GetNearestOtherCoupler()?.Module : null;
        }

        private void Awake()
        {
            this.BindCouplers();
        }

        private void OnValidate()
        {
            this.BindCouplers();
        }

        private void BindCouplers()
        {
            // Each coupler remembers its owning module — not the neighbour.
            this.next?.SetModule(this);
            this.previous?.SetModule(this);
        }
    }
}

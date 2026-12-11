using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Chainable level chunk. Owns next/previous <see cref="Coupler"/>s.
    /// Cross-scene neighbours are explicit links set by the streamer at snap time.
    /// </summary>
    public class LevelModule : MonoBehaviour
    {
        [Header("Couplers")]
        [SerializeField]
        private Coupler next;

        [SerializeField]
        private Coupler previous;

        private LevelModule linkedNext;
        private LevelModule linkedPrevious;

        public Coupler NextCoupler => this.next;

        public Coupler PreviousCoupler => this.previous;

        /// <summary>Module east of this one (explicit streamer link).</summary>
        public LevelModule LinkedNext => this.linkedNext;

        /// <summary>Module west of this one (explicit streamer link).</summary>
        public LevelModule LinkedPrevious => this.linkedPrevious;

        /// <summary>
        /// Module whose previous coupler was snapped onto this module's next coupler.
        /// </summary>
        public LevelModule GetNextModule() => this.linkedNext;

        /// <summary>
        /// Module whose next coupler was snapped onto this module's previous coupler.
        /// </summary>
        public LevelModule GetPreviousModule() => this.linkedPrevious;

        /// <summary>
        /// Sets mutual west→east adjacency. Clears conflicting previous links first.
        /// </summary>
        public static void LinkAdjacent(LevelModule west, LevelModule east)
        {
            var affected = new List<LevelModule>(4);

            if (west != null)
            {
                if (west.linkedNext != null && west.linkedNext.linkedPrevious == west)
                {
                    west.linkedNext.linkedPrevious = null;
                    affected.Add(west.linkedNext);
                }

                west.linkedNext = east;
                affected.Add(west);
            }

            if (east != null)
            {
                if (east.linkedPrevious != null && east.linkedPrevious.linkedNext == east)
                {
                    east.linkedPrevious.linkedNext = null;
                    affected.Add(east.linkedPrevious);
                }

                east.linkedPrevious = west;
                affected.Add(east);
            }

            NotifyLinksChanged(affected);
        }

        /// <summary>Clears this module's links and neighbours' pointers back to it.</summary>
        public void ClearLinks()
        {
            var affected = new List<LevelModule>(3) { this };

            if (this.linkedNext != null && this.linkedNext.linkedPrevious == this)
            {
                this.linkedNext.linkedPrevious = null;
                affected.Add(this.linkedNext);
            }

            if (this.linkedPrevious != null && this.linkedPrevious.linkedNext == this)
            {
                this.linkedPrevious.linkedNext = null;
                affected.Add(this.linkedPrevious);
            }

            this.linkedNext = null;
            this.linkedPrevious = null;

            NotifyLinksChanged(affected);
        }

        private static void NotifyLinksChanged(List<LevelModule> modules)
        {
            for (var i = 0; i < modules.Count; i++)
            {
                var module = modules[i];
                if (module == null || modules.IndexOf(module) < i)
                {
                    continue;
                }

                var room = module.GetComponent<Room>() ?? module.GetComponentInChildren<Room>(true);
                if (room != null)
                {
                    room.NotifyLinksChanged();
                }
            }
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

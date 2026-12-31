using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Holds spawned AI until the player is inside the room.
    /// The wave clock still runs, so the enemies are in the room. Their behavior graph stays off.
    /// </summary>
    public sealed class EncounterArrival
    {
        private readonly List<BehaviorGraphAgent> held = new();
        private bool waiting;
        private bool engaged;

        public bool IsWaiting => this.waiting && !this.engaged;

        /// <summary>
        /// True when this arm should let AI run.
        /// A host that waits, and a player who is still outside, leaves AI idle.
        /// </summary>
        public bool TryEngageOnArm(bool waitForPlayer, bool playerInside)
        {
            if (this.engaged)
            {
                return false;
            }

            if (waitForPlayer && !playerInside)
            {
                this.waiting = true;
                return false;
            }

            this.engaged = true;
            this.waiting = false;
            return true;
        }

        /// <summary>
        /// True when this room enter should release AI that arm left idle.
        /// A second enter does not release it again.
        /// </summary>
        public bool TryEngageOnEnter()
        {
            if (this.engaged || !this.waiting)
            {
                return false;
            }

            this.engaged = true;
            this.waiting = false;
            return true;
        }

        /// <summary>
        /// Turns the behavior graph off while <see cref="IsWaiting"/> is set.
        /// The GameObject stays active.
        /// </summary>
        public void NoteSpawned(GameObject instance)
        {
            if (!this.IsWaiting || instance == null)
            {
                return;
            }

            var agents = instance.GetComponentsInChildren<BehaviorGraphAgent>(true);
            for (var i = 0; i < agents.Length; i++)
            {
                var agent = agents[i];
                if (agent == null)
                {
                    continue;
                }

                agent.enabled = false;
                this.held.Add(agent);
            }
        }

        /// <summary>
        /// Turns held behavior graphs back on. The next tick starts them.
        /// </summary>
        public void Release()
        {
            for (var i = 0; i < this.held.Count; i++)
            {
                var agent = this.held[i];
                if (agent != null)
                {
                    agent.enabled = true;
                }
            }

            this.held.Clear();
        }
    }
}

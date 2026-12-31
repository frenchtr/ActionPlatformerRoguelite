using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Tracks spawned combatant <see cref="EntityId"/>s and publishes <see cref="RoomClearedSignal"/>
    /// once when the encounter reports cleared. Directors own spawn/wave state; this owns
    /// DiedSignal filtering and clear publish.
    /// </summary>
    public sealed class EncounterClearTracker
    {
        private readonly HashSet<EntityId> aliveEntityIds = new();
        private ISignalBus bus;
        private string roomId;
        private bool publishedCleared;

        public int TrackedAliveCount => this.aliveEntityIds.Count;

        public bool HasPublishedCleared => this.publishedCleared;

        public string RoomId => this.roomId;

        public void Configure(ISignalBus signalBus, string roomId)
        {
            this.bus = signalBus;
            this.roomId = roomId;
        }

        public void SetRoomId(string roomId)
        {
            this.roomId = roomId;
        }

        public void Reset()
        {
            this.aliveEntityIds.Clear();
            this.publishedCleared = false;
        }

        /// <summary>Drops tracked living ids without resetting the cleared publish latch.</summary>
        public void ClearAlive()
        {
            this.aliveEntityIds.Clear();
        }

        public void Register(EntityId entityId)
        {
            this.aliveEntityIds.Add(entityId);
        }

        /// <summary>
        /// Returns true when the death belonged to a tracked combatant (and was removed).
        /// </summary>
        public bool TryConsumeDeath(DiedSignal signal)
        {
            if (signal.Target is not Component component)
            {
                return false;
            }

            return this.aliveEntityIds.Remove(component.GetEntityId());
        }

        /// <summary>
        /// Publishes <see cref="RoomClearedSignal"/> at most once when <paramref name="isCleared"/>
        /// is true and publish is not suppressed (e.g. endless wave mode).
        /// The signal carries the outcome facts decided by <see cref="RoomClearOutcomes"/>.
        /// </summary>
        public bool TryPublishCleared(
            bool isCleared,
            bool suppressPublish = false,
            RoomClearOutcome outcome = default)
        {
            if (suppressPublish || this.publishedCleared || !isCleared)
            {
                return false;
            }

            this.publishedCleared = true;
            this.bus?.Publish(new RoomClearedSignal
            {
                RoomId = this.roomId,
                GrantFlatGold = outcome.GrantsFlatGold,
                SuppressGoldReward = outcome.SuppressGoldReward,
                SuppressClearFanfare = outcome.SuppressClearFanfare,
                HoldExit = outcome.HoldExit,
                Outcome = outcome,
            });
            return true;
        }
    }
}

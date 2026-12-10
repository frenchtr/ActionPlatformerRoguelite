using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Live pacing for one run. Intensity is the action, tension is what the player does,
    /// and fatigue is the load. Combat inputs do nothing in a safe room. Decay still runs.
    /// </summary>
    public sealed class RunPacingSession
    {
        private readonly PacingMeters meters = new PacingMeters();

        public RunPacingSession(RoomPacingSettings settings)
        {
            this.Settings = settings.ResolveUnset();
        }

        public RoomPacingSettings Settings { get; set; }

        public float Intensity => this.meters.Intensity;

        public float Tension => this.meters.Tension;

        public float Fatigue => this.meters.Fatigue;

        public TensionBehavior TensionBehavior => this.meters.Behavior;

        public int ConsecutiveFights { get; private set; }

        public bool HasPenalty { get; private set; }

        public RoomType PenalizedType { get; private set; }

        public bool HasLastRoom { get; private set; }

        public RoomType LastRoomType { get; private set; }

        /// <summary>
        /// True in a horde, elite, or boss. Home, gates, rests, shops, events, and crossroads are safe.
        /// </summary>
        public bool ThreatAllowed { get; private set; }

        public void Reset()
        {
            this.meters.Reset();
            this.ConsecutiveFights = 0;
            this.HasPenalty = false;
            this.PenalizedType = default;
            this.HasLastRoom = false;
            this.LastRoomType = default;
            this.ThreatAllowed = false;
        }

        public void NoteEntered(RoomType type)
        {
            this.HasLastRoom = true;
            this.LastRoomType = type;
            if (RoomPacingPortrait.IsPenaltyType(type))
            {
                this.HasPenalty = true;
                this.PenalizedType = type;
            }

            this.ThreatAllowed = RoomPacingPortrait.IsFight(type);
            if (type == RoomType.Event || type == RoomType.Crossroads)
            {
                this.meters.NoteChoice();
            }
        }

        public void NoteAttack()
        {
            this.meters.NoteAttack(this.ThreatAllowed);
        }

        public void NoteTelegraph()
        {
            this.meters.NoteTelegraph(this.ThreatAllowed);
        }

        public void NoteDefense()
        {
            this.meters.NoteDefense(this.ThreatAllowed);
        }

        public void NoteHeal(float healthBefore)
        {
            this.meters.NoteHeal(healthBefore, this.ThreatAllowed);
        }

        public void Tick(float deltaTime, in PacingObservation observation)
        {
            this.meters.Tick(deltaTime, this.ThreatAllowed, observation, this.Settings);
        }

        public void NoteCleared(RoomType type)
        {
            if (RoomPacingPortrait.IsFight(type))
            {
                this.ConsecutiveFights++;
                this.ThreatAllowed = false;
            }
            else if (RoomPacingPortrait.IsValley(type))
            {
                this.ConsecutiveFights = 0;
                this.ThreatAllowed = false;
            }

            if (this.HasPenalty
                && type != this.PenalizedType
                && RoomPacingPortrait.CanLiftPenalty(type))
            {
                this.HasPenalty = false;
            }
        }

        public RoomPacingPortrait ToPortrait(float healthFraction, float manaFraction, int gold)
        {
            return new RoomPacingPortrait(
                Mathf.Clamp01(healthFraction),
                Mathf.Clamp01(manaFraction),
                gold,
                Mathf.Clamp01(this.Intensity),
                Mathf.Clamp01(this.Tension),
                Mathf.Clamp01(this.Fatigue),
                this.ConsecutiveFights,
                this.HasPenalty,
                this.PenalizedType,
                this.HasLastRoom,
                this.LastRoomType);
        }
    }
}

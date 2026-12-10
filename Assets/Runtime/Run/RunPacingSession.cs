using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Live pacing for one run: intensity, the fight streak, and the repeat penalty.
    /// Intensity rises from combat pressure and decays over time. Safe rooms add nothing.
    /// </summary>
    public sealed class RunPacingSession
    {
        private readonly IntensityMeter meter = new IntensityMeter();

        public RunPacingSession(RoomPacingSettings settings)
        {
            this.Settings = settings.ResolveUnset();
        }

        public RoomPacingSettings Settings { get; set; }

        public float Intensity => this.meter.Value;

        public int ConsecutiveFights { get; private set; }

        public bool HasPenalty { get; private set; }

        public RoomType PenalizedType { get; private set; }

        /// <summary>
        /// True in a horde, elite, or boss. Home, gates, rests, shops, events, and crossroads are safe.
        /// </summary>
        public bool ThreatAllowed { get; private set; }

        public void Reset()
        {
            this.meter.Reset();
            this.ConsecutiveFights = 0;
            this.HasPenalty = false;
            this.PenalizedType = default;
            this.ThreatAllowed = false;
        }

        public void NoteEntered(RoomType type)
        {
            if (RoomPacingPortrait.IsPenaltyType(type))
            {
                this.HasPenalty = true;
                this.PenalizedType = type;
            }

            this.ThreatAllowed = RoomPacingPortrait.IsFight(type);
        }

        public void NoteAttack(float potentialDamage)
        {
            this.meter.NoteAttack(potentialDamage, this.ThreatAllowed);
        }

        public void NoteDefense(float avoidedDamage)
        {
            this.meter.NoteDefense(avoidedDamage, this.ThreatAllowed, this.Settings);
        }

        public void Tick(
            float deltaTime,
            int surroundingEnemies,
            bool eliteOrBossPresent,
            float healthFraction)
        {
            this.meter.Tick(
                deltaTime,
                this.ThreatAllowed,
                surroundingEnemies,
                eliteOrBossPresent,
                healthFraction,
                this.Settings);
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
                this.Intensity,
                this.ConsecutiveFights,
                this.HasPenalty,
                this.PenalizedType);
        }
    }
}

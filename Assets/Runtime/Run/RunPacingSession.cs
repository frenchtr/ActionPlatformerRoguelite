using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Live pacing for one run: intensity, the fight streak, and the repeat penalty.
    /// </summary>
    public sealed class RunPacingSession
    {
        private bool trackingFight;
        private float minHealth = 1f;

        public RunPacingSession(RoomPacingSettings settings)
        {
            this.Settings = settings.ResolveUnset();
        }

        public RoomPacingSettings Settings { get; set; }

        public float Intensity { get; private set; }

        public int ConsecutiveFights { get; private set; }

        public bool HasPenalty { get; private set; }

        public RoomType PenalizedType { get; private set; }

        public void Reset()
        {
            this.Intensity = 0f;
            this.ConsecutiveFights = 0;
            this.HasPenalty = false;
            this.PenalizedType = default;
            this.trackingFight = false;
            this.minHealth = 1f;
        }

        public void NoteEntered(RoomType type, float healthFraction)
        {
            if (RoomPacingPortrait.IsPenaltyType(type))
            {
                this.HasPenalty = true;
                this.PenalizedType = type;
            }

            if (RoomPacingPortrait.IsFight(type))
            {
                this.trackingFight = true;
                this.minHealth = Mathf.Clamp01(healthFraction);
                return;
            }

            this.trackingFight = false;
        }

        public void NoteHealth(float healthFraction)
        {
            if (!this.trackingFight)
            {
                return;
            }

            this.minHealth = Mathf.Min(this.minHealth, Mathf.Clamp01(healthFraction));
        }

        public void NoteCleared(RoomType type, float healthFraction)
        {
            if (this.trackingFight)
            {
                this.minHealth = Mathf.Min(this.minHealth, Mathf.Clamp01(healthFraction));
            }

            var settings = this.Settings.ResolveUnset();
            if (RoomPacingPortrait.IsFight(type))
            {
                var closeness = this.trackingFight ? 1f - this.minHealth : 0f;
                this.Intensity += closeness * settings.IntensityGainPerCloseFight;
                this.ConsecutiveFights++;
                this.trackingFight = false;
                this.minHealth = 1f;
            }
            else if (RoomPacingPortrait.IsValley(type))
            {
                this.Intensity -= settings.IntensityDropPerValley;
                this.ConsecutiveFights = 0;
                this.trackingFight = false;
            }

            this.Intensity = Mathf.Clamp01(this.Intensity);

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

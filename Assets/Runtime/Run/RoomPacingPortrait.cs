using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Facts the room offer scorer reads. Vitals are fractions in 0–1.
    /// A missing vital is stored as full so it does not invent a Rest.
    /// </summary>
    public readonly struct RoomPacingPortrait
    {
        public RoomPacingPortrait(
            float healthFraction,
            float manaFraction,
            int gold,
            float intensity,
            float tension,
            float fatigue,
            int consecutiveFights,
            bool hasPenalty,
            RoomType penalizedType,
            bool hasLastRoom = false,
            RoomType lastRoomType = default)
        {
            this.HealthFraction = healthFraction;
            this.ManaFraction = manaFraction;
            this.Gold = gold;
            this.Intensity = intensity;
            this.Tension = tension;
            this.Fatigue = fatigue;
            this.ConsecutiveFights = consecutiveFights;
            this.HasPenalty = hasPenalty;
            this.PenalizedType = penalizedType;
            this.HasLastRoom = hasLastRoom;
            this.LastRoomType = lastRoomType;
        }

        public static RoomPacingPortrait Neutral { get; } = new RoomPacingPortrait(
            healthFraction: 1f,
            manaFraction: 1f,
            gold: 0,
            intensity: 0f,
            tension: 0f,
            fatigue: 0f,
            consecutiveFights: 0,
            hasPenalty: false,
            penalizedType: default);

        public float HealthFraction { get; }

        public float ManaFraction { get; }

        public int Gold { get; }

        public float Intensity { get; }

        public float Tension { get; }

        public float Fatigue { get; }

        public int ConsecutiveFights { get; }

        public bool HasPenalty { get; }

        public RoomType PenalizedType { get; }

        public bool HasLastRoom { get; }

        public RoomType LastRoomType { get; }

        public static bool IsFight(RoomType type)
        {
            return type == RoomType.Horde || type == RoomType.Elite || type == RoomType.Boss;
        }

        public static bool IsValley(RoomType type)
        {
            return type == RoomType.Rest || type == RoomType.Shop || type == RoomType.Event;
        }

        /// <summary>
        /// Types that take the repeat penalty when they are the last one entered.
        /// </summary>
        public static bool IsPenaltyType(RoomType type)
        {
            return type == RoomType.Horde
                || type == RoomType.Elite
                || type == RoomType.Shop
                || type == RoomType.Rest
                || type == RoomType.Event;
        }

        /// <summary>
        /// Clears that can lift the penalty when they are a different type.
        /// Crossroads and gates do not.
        /// </summary>
        public static bool CanLiftPenalty(RoomType type)
        {
            return IsFight(type) || IsValley(type);
        }

        /// <summary>
        /// Neutral vitals, with the fight streak and repeat penalty read from rooms already placed.
        /// Crossroads does not advance either.
        /// </summary>
        public static RoomPacingPortrait FromPlacedRooms(IReadOnlyList<RoomType> placed)
        {
            var consecutive = 0;
            var hasPenalty = false;
            var penalized = default(RoomType);
            var hasLast = placed != null && placed.Count > 0;
            var last = default(RoomType);
            if (placed != null)
            {
                for (var i = 0; i < placed.Count; i++)
                {
                    var type = placed[i];
                    if (IsFight(type))
                    {
                        consecutive++;
                    }
                    else if (IsValley(type))
                    {
                        consecutive = 0;
                    }

                    if (IsPenaltyType(type))
                    {
                        hasPenalty = true;
                        penalized = type;
                    }

                    last = type;
                }
            }

            return new RoomPacingPortrait(
                healthFraction: 1f,
                manaFraction: 1f,
                gold: 0,
                intensity: 0f,
                tension: 0f,
                fatigue: 0f,
                consecutiveFights: consecutive,
                hasPenalty: hasPenalty,
                penalizedType: penalized,
                hasLastRoom: hasLast,
                lastRoomType: last);
        }
    }
}

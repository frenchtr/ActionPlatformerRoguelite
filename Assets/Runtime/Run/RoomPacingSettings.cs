using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Inspector knobs for the room-offer scorer and the intensity meter.
    /// </summary>
    [Serializable]
    public struct RoomPacingSettings
    {
        [Min(0f)]
        [Tooltip("Added to the Rest multiplier for each fraction of health missing.")]
        public float healthRestWeight;

        [Min(0f)]
        [Tooltip("Added to the Rest multiplier for each fraction of mana missing.")]
        public float manaRestWeight;

        [Min(0f)]
        [Tooltip("Gold on hand that doubles the Shop multiplier. Shop score is 1 + gold / (gold + this).")]
        public float goldHalfSaturation;

        [Min(0f)]
        [Tooltip("Each consecutive fight divides Horde and Elite scores by 1 + streak * this.")]
        public float fightFatiguePerStreak;

        [Min(0f)]
        [Tooltip("At full intensity, Horde and Elite are multiplied by 1 - this, then held at the floor.")]
        public float intensityFightDamp;

        [Range(0f, 1f)]
        [Tooltip("Horde and Elite multipliers never fall below this, so a fight can still be offered.")]
        public float fightIntensityFloor;

        [Min(0f)]
        [Tooltip("At full intensity, Rest, Shop, and Event are multiplied by 1 + this.")]
        public float intensityValleyBoost;

        [Range(0f, 1f)]
        [Tooltip("The room type just entered is multiplied by this until a different type is cleared.")]
        public float repeatPenalty;

        [Min(0f)]
        [Tooltip("Intensity gained on a fight clear is closeness (1 - lowest health) times this.")]
        public float intensityGainPerCloseFight;

        [Min(0f)]
        [Tooltip("Intensity lost when a Rest, Shop, or Event is cleared.")]
        public float intensityDropPerValley;

        public static RoomPacingSettings Default => new RoomPacingSettings
        {
            healthRestWeight = 1.5f,
            manaRestWeight = 1f,
            goldHalfSaturation = 30f,
            fightFatiguePerStreak = 0.35f,
            intensityFightDamp = 0.75f,
            fightIntensityFloor = 0.05f,
            intensityValleyBoost = 1.25f,
            repeatPenalty = 0.4f,
            intensityGainPerCloseFight = 0.35f,
            intensityDropPerValley = 0.25f,
        };

        public float HealthRestWeight => Mathf.Max(0f, this.healthRestWeight);

        public float ManaRestWeight => Mathf.Max(0f, this.manaRestWeight);

        public float GoldHalfSaturation => this.goldHalfSaturation > 0f ? this.goldHalfSaturation : 30f;

        public float FightFatiguePerStreak => Mathf.Max(0f, this.fightFatiguePerStreak);

        public float IntensityFightDamp => Mathf.Max(0f, this.intensityFightDamp);

        public float FightIntensityFloor => Mathf.Clamp01(this.fightIntensityFloor);

        public float IntensityValleyBoost => Mathf.Max(0f, this.intensityValleyBoost);

        public float RepeatPenalty => Mathf.Clamp01(this.repeatPenalty);

        public float IntensityGainPerCloseFight => Mathf.Max(0f, this.intensityGainPerCloseFight);

        public float IntensityDropPerValley => Mathf.Max(0f, this.intensityDropPerValley);

        /// <summary>
        /// A scene that predates this field deserializes as zeros. That is the default policy.
        /// </summary>
        public RoomPacingSettings ResolveUnset()
        {
            if (this.healthRestWeight == 0f
                && this.manaRestWeight == 0f
                && this.goldHalfSaturation == 0f
                && this.fightFatiguePerStreak == 0f
                && this.intensityFightDamp == 0f
                && this.fightIntensityFloor == 0f
                && this.intensityValleyBoost == 0f
                && this.repeatPenalty == 0f
                && this.intensityGainPerCloseFight == 0f
                && this.intensityDropPerValley == 0f)
            {
                return Default;
            }

            return this;
        }
    }
}

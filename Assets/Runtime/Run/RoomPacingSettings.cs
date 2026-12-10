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
        [Header("Room scores")]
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
        [Tooltip("At full intensity, Rest, Shop, Event, and Crossroads are multiplied by 1 + this.")]
        public float intensityValleyBoost;

        [Min(0f)]
        [Tooltip("Crossroads weight added at full intensity, then multiplied by the valley boost. Scales with the current intensity.")]
        public float crossroadsOfferWeight;

        [Range(0f, 1f)]
        [Tooltip("The room type just entered is multiplied by this until a different type is cleared.")]
        public float repeatPenalty;

        [Header("Intensity")]
        [Min(0f)]
        [Tooltip("How fast intensity falls toward a quieter target, per second. 0.08 clears a full bar in about 12 seconds of safety, so a rest, shop, event, or crossroads can cool a fight and a short gate cannot.")]
        public float intensityDecayPerSecond;

        [Min(0f)]
        [Tooltip("How fast intensity climbs toward the live threat, per second.")]
        public float intensityRisePerSecond;

        [Min(0f)]
        [Tooltip("How quickly recent attacks, damage, and defenses are forgotten, per second.")]
        public float threatMemoryDecayPerSecond;

        [Min(0f)]
        [Tooltip("Recent attacks that fill the attack-frequency contribution.")]
        public float attackHeatSaturation;

        [Min(0f)]
        [Tooltip("Share of the meter filled by attack frequency at saturation.")]
        public float attackWeight;

        [Min(0f)]
        [Tooltip("Recent potential damage that fills the damage contribution.")]
        public float damageHeatSaturation;

        [Min(0f)]
        [Tooltip("Share of the meter filled by potential damage at saturation.")]
        public float damageWeight;

        [Min(0f)]
        [Tooltip("Share of the meter filled while an elite or boss is alive.")]
        public float eliteWeight;

        [Min(0f)]
        [Tooltip("Nearby living enemies that fill the surround contribution.")]
        public float surroundSaturation;

        [Min(0f)]
        [Tooltip("Share of the meter filled when that many enemies are around the player.")]
        public float surroundWeight;

        [Min(0f)]
        [Tooltip("Seconds of being surrounded that fill the duration contribution.")]
        public float surroundedDurationSaturation;

        [Min(0f)]
        [Tooltip("Share of the meter filled after that many seconds surrounded.")]
        public float surroundedDurationWeight;

        [Min(1)]
        [Tooltip("Living enemies inside the surround radius before the player counts as surrounded.")]
        public int surroundCountForDuration;

        [Min(0f)]
        [Tooltip("Distance, in metres, that counts as surrounding the player.")]
        public float surroundRadius;

        [Min(0f)]
        [Tooltip("Share of the meter filled at empty health. The curve is a power of missing health, not a cutoff.")]
        public float lowHealthWeight;

        [Min(0f)]
        [Tooltip("Power on missing health. 1 is linear. Higher stays quiet until health is actually low.")]
        public float lowHealthExponent;

        [Min(0f)]
        [Tooltip("Recent dodges, parries, blocks, and timed blocks that fill the defense contribution.")]
        public float defenseHeatSaturation;

        [Min(0f)]
        [Tooltip("Share of the meter filled by those defenses at saturation.")]
        public float defenseWeight;

        [Min(0f)]
        [Tooltip("Avoided damage added on top of one defense pulse is this damage divided by this.")]
        public float defenseDamageDivisor;

        public static RoomPacingSettings Default => new RoomPacingSettings
        {
            healthRestWeight = 1.5f,
            manaRestWeight = 1f,
            goldHalfSaturation = 30f,
            fightFatiguePerStreak = 0.35f,
            intensityFightDamp = 0.75f,
            fightIntensityFloor = 0.05f,
            intensityValleyBoost = 1.25f,
            crossroadsOfferWeight = 20f,
            repeatPenalty = 0.4f,
            intensityDecayPerSecond = 0.08f,
            intensityRisePerSecond = 0.5f,
            threatMemoryDecayPerSecond = 0.35f,
            attackHeatSaturation = 6f,
            attackWeight = 0.28f,
            damageHeatSaturation = 80f,
            damageWeight = 0.22f,
            eliteWeight = 0.25f,
            surroundSaturation = 6f,
            surroundWeight = 0.18f,
            surroundedDurationSaturation = 6f,
            surroundedDurationWeight = 0.15f,
            surroundCountForDuration = 3,
            surroundRadius = 4f,
            lowHealthWeight = 0.22f,
            lowHealthExponent = 1.6f,
            defenseHeatSaturation = 4f,
            defenseWeight = 0.16f,
            defenseDamageDivisor = 40f,
        };

        public float HealthRestWeight => Mathf.Max(0f, this.healthRestWeight);

        public float ManaRestWeight => Mathf.Max(0f, this.manaRestWeight);

        public float GoldHalfSaturation => this.goldHalfSaturation > 0f ? this.goldHalfSaturation : 30f;

        public float FightFatiguePerStreak => Mathf.Max(0f, this.fightFatiguePerStreak);

        public float IntensityFightDamp => Mathf.Max(0f, this.intensityFightDamp);

        public float FightIntensityFloor => Mathf.Clamp01(this.fightIntensityFloor);

        public float IntensityValleyBoost => Mathf.Max(0f, this.intensityValleyBoost);

        public float CrossroadsOfferWeight => Mathf.Max(0f, this.crossroadsOfferWeight);

        public float RepeatPenalty => Mathf.Clamp01(this.repeatPenalty);

        public float IntensityDecayPerSecond => Mathf.Max(0f, this.intensityDecayPerSecond);

        public float IntensityRisePerSecond => Mathf.Max(0f, this.intensityRisePerSecond);

        public float ThreatMemoryDecayPerSecond => Mathf.Max(0f, this.threatMemoryDecayPerSecond);

        public float AttackHeatSaturation => Mathf.Max(0f, this.attackHeatSaturation);

        public float AttackWeight => Mathf.Max(0f, this.attackWeight);

        public float DamageHeatSaturation => Mathf.Max(0f, this.damageHeatSaturation);

        public float DamageWeight => Mathf.Max(0f, this.damageWeight);

        public float EliteWeight => Mathf.Max(0f, this.eliteWeight);

        public float SurroundSaturation => Mathf.Max(0f, this.surroundSaturation);

        public float SurroundWeight => Mathf.Max(0f, this.surroundWeight);

        public float SurroundedDurationSaturation => Mathf.Max(0f, this.surroundedDurationSaturation);

        public float SurroundedDurationWeight => Mathf.Max(0f, this.surroundedDurationWeight);

        public int SurroundCountForDuration =>
            this.surroundCountForDuration > 0 ? this.surroundCountForDuration : 3;

        public float SurroundRadius => this.surroundRadius > 0f ? this.surroundRadius : 4f;

        public float LowHealthWeight => Mathf.Max(0f, this.lowHealthWeight);

        public float LowHealthExponent => this.lowHealthExponent > 0f ? this.lowHealthExponent : 1.6f;

        public float DefenseHeatSaturation => Mathf.Max(0f, this.defenseHeatSaturation);

        public float DefenseWeight => Mathf.Max(0f, this.defenseWeight);

        public float DefenseDamageDivisor => this.defenseDamageDivisor > 0f ? this.defenseDamageDivisor : 40f;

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
                && this.crossroadsOfferWeight == 0f
                && this.repeatPenalty == 0f
                && this.intensityDecayPerSecond == 0f
                && this.intensityRisePerSecond == 0f
                && this.threatMemoryDecayPerSecond == 0f
                && this.attackHeatSaturation == 0f
                && this.attackWeight == 0f
                && this.damageHeatSaturation == 0f
                && this.damageWeight == 0f
                && this.eliteWeight == 0f
                && this.surroundSaturation == 0f
                && this.surroundWeight == 0f
                && this.surroundedDurationSaturation == 0f
                && this.surroundedDurationWeight == 0f
                && this.surroundCountForDuration == 0
                && this.surroundRadius == 0f
                && this.lowHealthWeight == 0f
                && this.lowHealthExponent == 0f
                && this.defenseHeatSaturation == 0f
                && this.defenseWeight == 0f
                && this.defenseDamageDivisor == 0f)
            {
                return Default;
            }

            return this;
        }
    }
}

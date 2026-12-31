using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// Inspector knobs for the room-offer scorer and the three pacing meters.
    /// The meters share one rise and one decay.
    /// </summary>
    [Serializable]
    public struct RoomPacingSettings
    {
        private const float DefaultEventStreakWeight = 0.75f;
        private const float DefaultRestTensionWeight = 1f;
        private const float DefaultRestFatigueWeight = 1f;
        private const float DefaultTelegraphHeatSaturation = 4f;
        private const float DefaultTelegraphWeight = 0.25f;
        private const float DefaultFatigueDefenseWeight = 0.6f;
        private const float DefaultFatigueTelegraphWeight = 0.45f;
        private const float DefaultFatigueSurroundedWeight = 0.4f;
        private const float DefaultFatigueChoiceWeight = 0.55f;
        private const float DefaultDamageHeatSaturation = 80f;
        private const float DefaultDamageWeight = 0.5f;
        private const float DefaultEliteWeight = 0.4f;
        private const float DefaultLowHealthWeight = 0.45f;
        private const float DefaultLowHealthExponent = 1.6f;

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
        [Tooltip("Each consecutive fight divides the Horde score by 1 + streak * this.")]
        public float fightFatiguePerStreak;

        [Min(0f)]
        [Tooltip("At full pressure, Horde, Elite, Event, and Crossroads are multiplied by 1 - this, then held at the floor. Horde reads all three meters. Elite reads tension and fatigue.")]
        public float intensityFightDamp;

        [Range(0f, 1f)]
        [Tooltip("Fight and breather multipliers never fall below this, so a room can still be offered.")]
        public float fightIntensityFloor;

        [Min(0f)]
        [Tooltip("At full intensity, Event and Crossroads are multiplied by 1 + this. High fatigue multiplies that boost back down.")]
        public float intensityValleyBoost;

        [Min(0f)]
        [Tooltip("Added to the Event and Crossroads multiplier when the fight streak is full. A full streak is three fights.")]
        public float eventStreakWeight;

        [Min(0f)]
        [Tooltip("Added to the Rest multiplier at full tension.")]
        public float restTensionWeight;

        [Min(0f)]
        [Tooltip("Added to the Rest multiplier at full fatigue.")]
        public float restFatigueWeight;

        [Min(0f)]
        [Tooltip("Crossroads weight added for a full intensity or a full fight streak, then pulled down by fatigue.")]
        public float crossroadsOfferWeight;

        [Range(0f, 1f)]
        [Tooltip("The room type just entered is multiplied by this until a different type is cleared.")]
        public float repeatPenalty;

        [Header("Meters")]
        [Min(0f)]
        [Tooltip("How fast a meter falls toward a quieter target, per second. 0.008 clears a full bar in about two minutes, so a fight stays warm through the next gate.")]
        public float intensityDecayPerSecond;

        [Min(0f)]
        [Tooltip("How fast a meter climbs toward its target, per second. Shared by intensity, tension, and fatigue.")]
        public float intensityRisePerSecond;

        [Min(0f)]
        [Tooltip("How quickly recent attacks, damage, telegraphs, and defenses are forgotten, per second.")]
        public float threatMemoryDecayPerSecond;

        [Header("Intensity")]
        [Min(0f)]
        [Tooltip("Recent enemy attacks that fill the attack-frequency contribution.")]
        public float attackHeatSaturation;

        [Min(0f)]
        [Tooltip("Share of intensity filled by attack frequency at saturation.")]
        public float attackWeight;

        [Min(0f)]
        [Tooltip("Recent telegraphs that fill the telegraph contribution.")]
        public float telegraphHeatSaturation;

        [Min(0f)]
        [Tooltip("Share of intensity filled by telegraphs at saturation.")]
        public float telegraphWeight;

        [Min(0f)]
        [Tooltip("Nearby living enemies that fill the surround contribution.")]
        public float surroundSaturation;

        [Min(0f)]
        [Tooltip("Share of intensity filled when that many enemies are around the player.")]
        public float surroundWeight;

        [Min(0f)]
        [Tooltip("Seconds of being surrounded that fill the duration contribution.")]
        public float surroundedDurationSaturation;

        [Min(0f)]
        [Tooltip("Share of intensity filled after that many seconds surrounded.")]
        public float surroundedDurationWeight;

        [Min(1)]
        [Tooltip("Living enemies inside the surround radius before the player counts as surrounded.")]
        public int surroundCountForDuration;

        [Min(0f)]
        [Tooltip("Distance, in metres, that counts as surrounding the player.")]
        public float surroundRadius;

        [Min(0f)]
        [Tooltip("Recent dodges, parries, blocks, and timed blocks that fill the defense contribution.")]
        public float defenseHeatSaturation;

        [Min(0f)]
        [Tooltip("Share of intensity filled by those defenses at saturation.")]
        public float defenseWeight;

        [Header("Fatigue")]
        [Min(0f)]
        [Tooltip("Share of fatigue filled by defense inputs at the defense saturation.")]
        public float fatigueDefenseWeight;

        [Min(0f)]
        [Tooltip("Share of fatigue filled by piled-up telegraphs at the telegraph saturation.")]
        public float fatigueTelegraphWeight;

        [Min(0f)]
        [Tooltip("Share of fatigue filled after the surrounded-duration saturation.")]
        public float fatigueSurroundedWeight;

        [Min(0f)]
        [Tooltip("Fatigue added by entering an Event or a Crossroads. The pulse then decays.")]
        public float fatigueChoiceWeight;

        [Header("Tension")]
        [Min(0f)]
        [Tooltip("Recent potential damage that fills the damage contribution.")]
        public float damageHeatSaturation;

        [Min(0f)]
        [Tooltip("Share of tension filled by potential damage at saturation.")]
        public float damageWeight;

        [Min(0f)]
        [Tooltip("Share of tension filled while a living elite or boss is present.")]
        public float eliteWeight;

        [Min(0f)]
        [Tooltip("Share of tension filled at empty health. The curve is quiet near full.")]
        public float lowHealthWeight;

        [Min(0f)]
        [Tooltip("Exponent on missing health. Above 1 stays quiet until health is actually low.")]
        public float lowHealthExponent;

        public static RoomPacingSettings Default => new RoomPacingSettings
        {
            healthRestWeight = 1.5f,
            manaRestWeight = 1f,
            goldHalfSaturation = 30f,
            fightFatiguePerStreak = 0.35f,
            intensityFightDamp = 0.75f,
            fightIntensityFloor = 0.05f,
            intensityValleyBoost = 1.25f,
            eventStreakWeight = DefaultEventStreakWeight,
            restTensionWeight = DefaultRestTensionWeight,
            restFatigueWeight = DefaultRestFatigueWeight,
            crossroadsOfferWeight = 20f,
            repeatPenalty = 0.4f,
            intensityDecayPerSecond = 0.008f,
            intensityRisePerSecond = 0.5f,
            threatMemoryDecayPerSecond = 0.35f,
            attackHeatSaturation = 6f,
            attackWeight = 0.45f,
            telegraphHeatSaturation = DefaultTelegraphHeatSaturation,
            telegraphWeight = DefaultTelegraphWeight,
            surroundSaturation = 6f,
            surroundWeight = 0.3f,
            surroundedDurationSaturation = 6f,
            surroundedDurationWeight = 0.25f,
            surroundCountForDuration = 3,
            surroundRadius = 4f,
            defenseHeatSaturation = 4f,
            defenseWeight = 0.4f,
            fatigueDefenseWeight = DefaultFatigueDefenseWeight,
            fatigueTelegraphWeight = DefaultFatigueTelegraphWeight,
            fatigueSurroundedWeight = DefaultFatigueSurroundedWeight,
            fatigueChoiceWeight = DefaultFatigueChoiceWeight,
            damageHeatSaturation = DefaultDamageHeatSaturation,
            damageWeight = DefaultDamageWeight,
            eliteWeight = DefaultEliteWeight,
            lowHealthWeight = DefaultLowHealthWeight,
            lowHealthExponent = DefaultLowHealthExponent,
        };

        public float HealthRestWeight => Mathf.Max(0f, this.healthRestWeight);

        public float ManaRestWeight => Mathf.Max(0f, this.manaRestWeight);

        public float GoldHalfSaturation => this.goldHalfSaturation > 0f ? this.goldHalfSaturation : 30f;

        public float FightFatiguePerStreak => Mathf.Max(0f, this.fightFatiguePerStreak);

        public float IntensityFightDamp => Mathf.Max(0f, this.intensityFightDamp);

        public float FightIntensityFloor => Mathf.Clamp01(this.fightIntensityFloor);

        public float IntensityValleyBoost => Mathf.Max(0f, this.intensityValleyBoost);

        public float EventStreakWeight => this.eventStreakWeight > 0f ? this.eventStreakWeight : DefaultEventStreakWeight;

        public float RestTensionWeight => this.restTensionWeight > 0f ? this.restTensionWeight : DefaultRestTensionWeight;

        public float RestFatigueWeight => this.restFatigueWeight > 0f ? this.restFatigueWeight : DefaultRestFatigueWeight;

        public float CrossroadsOfferWeight => Mathf.Max(0f, this.crossroadsOfferWeight);

        public float RepeatPenalty => Mathf.Clamp01(this.repeatPenalty);

        public float IntensityDecayPerSecond => Mathf.Max(0f, this.intensityDecayPerSecond);

        public float IntensityRisePerSecond => Mathf.Max(0f, this.intensityRisePerSecond);

        public float ThreatMemoryDecayPerSecond => Mathf.Max(0f, this.threatMemoryDecayPerSecond);

        public float AttackHeatSaturation => Mathf.Max(0f, this.attackHeatSaturation);

        public float AttackWeight => Mathf.Max(0f, this.attackWeight);

        public float TelegraphHeatSaturation =>
            this.telegraphHeatSaturation > 0f ? this.telegraphHeatSaturation : DefaultTelegraphHeatSaturation;

        public float TelegraphWeight => this.telegraphWeight > 0f ? this.telegraphWeight : DefaultTelegraphWeight;

        public float SurroundSaturation => Mathf.Max(0f, this.surroundSaturation);

        public float SurroundWeight => Mathf.Max(0f, this.surroundWeight);

        public float SurroundedDurationSaturation => Mathf.Max(0f, this.surroundedDurationSaturation);

        public float SurroundedDurationWeight => Mathf.Max(0f, this.surroundedDurationWeight);

        public int SurroundCountForDuration =>
            this.surroundCountForDuration > 0 ? this.surroundCountForDuration : 3;

        public float SurroundRadius => this.surroundRadius > 0f ? this.surroundRadius : 4f;

        public float DefenseHeatSaturation => Mathf.Max(0f, this.defenseHeatSaturation);

        public float DefenseWeight => Mathf.Max(0f, this.defenseWeight);

        public float FatigueDefenseWeight =>
            this.fatigueDefenseWeight > 0f ? this.fatigueDefenseWeight : DefaultFatigueDefenseWeight;

        public float FatigueTelegraphWeight =>
            this.fatigueTelegraphWeight > 0f ? this.fatigueTelegraphWeight : DefaultFatigueTelegraphWeight;

        public float FatigueSurroundedWeight =>
            this.fatigueSurroundedWeight > 0f ? this.fatigueSurroundedWeight : DefaultFatigueSurroundedWeight;

        public float FatigueChoiceWeight =>
            this.fatigueChoiceWeight > 0f ? this.fatigueChoiceWeight : DefaultFatigueChoiceWeight;

        public float DamageHeatSaturation =>
            this.damageHeatSaturation > 0f ? this.damageHeatSaturation : DefaultDamageHeatSaturation;

        public float DamageWeight => this.damageWeight > 0f ? this.damageWeight : DefaultDamageWeight;

        public float EliteWeight => this.eliteWeight > 0f ? this.eliteWeight : DefaultEliteWeight;

        public float LowHealthWeight => this.lowHealthWeight > 0f ? this.lowHealthWeight : DefaultLowHealthWeight;

        public float LowHealthExponent =>
            this.lowHealthExponent > 0f ? this.lowHealthExponent : DefaultLowHealthExponent;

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
                && this.eventStreakWeight == 0f
                && this.restTensionWeight == 0f
                && this.restFatigueWeight == 0f
                && this.crossroadsOfferWeight == 0f
                && this.repeatPenalty == 0f
                && this.intensityDecayPerSecond == 0f
                && this.intensityRisePerSecond == 0f
                && this.threatMemoryDecayPerSecond == 0f
                && this.attackHeatSaturation == 0f
                && this.attackWeight == 0f
                && this.telegraphHeatSaturation == 0f
                && this.telegraphWeight == 0f
                && this.surroundSaturation == 0f
                && this.surroundWeight == 0f
                && this.surroundedDurationSaturation == 0f
                && this.surroundedDurationWeight == 0f
                && this.surroundCountForDuration == 0
                && this.surroundRadius == 0f
                && this.defenseHeatSaturation == 0f
                && this.defenseWeight == 0f
                && this.fatigueDefenseWeight == 0f
                && this.fatigueTelegraphWeight == 0f
                && this.fatigueSurroundedWeight == 0f
                && this.fatigueChoiceWeight == 0f
                && this.damageHeatSaturation == 0f
                && this.damageWeight == 0f
                && this.eliteWeight == 0f
                && this.lowHealthWeight == 0f
                && this.lowHealthExponent == 0f)
            {
                return Default;
            }

            return this;
        }
    }
}

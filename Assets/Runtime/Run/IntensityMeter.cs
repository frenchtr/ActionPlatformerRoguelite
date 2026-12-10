using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Live threat. Combat inputs push a target up. The meter eases toward that target,
    /// and toward zero when the room is safe or the pressure stops.
    /// </summary>
    public sealed class IntensityMeter
    {
        private float attackHeat;
        private float damageHeat;
        private float defenseHeat;
        private float surroundedSeconds;

        public float Value { get; private set; }

        public void Reset()
        {
            this.Value = 0f;
            this.attackHeat = 0f;
            this.damageHeat = 0f;
            this.defenseHeat = 0f;
            this.surroundedSeconds = 0f;
        }

        public void NoteAttack(float potentialDamage, bool allowsThreat)
        {
            if (!allowsThreat)
            {
                return;
            }

            this.attackHeat += 1f;
            if (potentialDamage > 0f)
            {
                this.damageHeat += potentialDamage;
            }
        }

        public void NoteDefense(float avoidedDamage, bool allowsThreat, RoomPacingSettings settings)
        {
            if (!allowsThreat)
            {
                return;
            }

            var pulse = 1f;
            var divisor = settings.ResolveUnset().DefenseDamageDivisor;
            if (avoidedDamage > 0f && divisor > 0f)
            {
                pulse += avoidedDamage / divisor;
            }

            this.defenseHeat += pulse;
        }

        public void Tick(
            float deltaTime,
            bool allowsThreat,
            int surroundingEnemies,
            bool eliteOrBossPresent,
            float healthFraction,
            RoomPacingSettings settings)
        {
            var resolved = settings.ResolveUnset();
            deltaTime = Mathf.Max(0f, deltaTime);
            var memory = Mathf.Exp(-resolved.ThreatMemoryDecayPerSecond * deltaTime);
            this.attackHeat *= memory;
            this.damageHeat *= memory;
            this.defenseHeat *= memory;

            var surrounded = allowsThreat && surroundingEnemies >= resolved.SurroundCountForDuration;
            if (surrounded)
            {
                this.surroundedSeconds += deltaTime;
            }
            else
            {
                this.surroundedSeconds *= memory;
            }

            var target = 0f;
            if (allowsThreat)
            {
                var frequency = Saturate(this.attackHeat, resolved.AttackHeatSaturation);
                var damage = Saturate(this.damageHeat, resolved.DamageHeatSaturation);
                var defense = Saturate(this.defenseHeat, resolved.DefenseHeatSaturation);
                var crowd = Saturate(Mathf.Max(0, surroundingEnemies), resolved.SurroundSaturation);
                var duration = Saturate(this.surroundedSeconds, resolved.SurroundedDurationSaturation);
                var elite = eliteOrBossPresent ? 1f : 0f;
                var lowHealth = LowHealthCurve(healthFraction, resolved.LowHealthExponent);
                target = Mathf.Clamp01(
                    (frequency * resolved.AttackWeight)
                    + (damage * resolved.DamageWeight)
                    + (elite * resolved.EliteWeight)
                    + (crowd * resolved.SurroundWeight)
                    + (duration * resolved.SurroundedDurationWeight)
                    + (lowHealth * resolved.LowHealthWeight)
                    + (defense * resolved.DefenseWeight));
            }

            var rate = target > this.Value
                ? resolved.IntensityRisePerSecond
                : resolved.IntensityDecayPerSecond;
            this.Value = Mathf.MoveTowards(this.Value, target, rate * deltaTime);
        }

        /// <summary>
        /// 0 at full health, 1 at empty. Exponents above 1 stay quiet until health is actually low.
        /// </summary>
        public static float LowHealthCurve(float healthFraction, float exponent)
        {
            var missing = Mathf.Clamp01(1f - healthFraction);
            if (missing <= 0f)
            {
                return 0f;
            }

            var power = exponent > 0f ? exponent : RoomPacingSettings.Default.LowHealthExponent;
            return Mathf.Pow(missing, power);
        }

        private static float Saturate(float value, float saturation)
        {
            if (value <= 0f)
            {
                return 0f;
            }

            if (saturation <= 0f)
            {
                return 1f;
            }

            return Mathf.Clamp01(value / saturation);
        }
    }
}

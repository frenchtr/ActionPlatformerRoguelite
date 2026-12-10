using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Intensity, tension, and fatigue for one run. They share a rise and a decay.
    /// Safe rooms add no combat pressure. Decay still runs.
    /// Intensity is the action. Tension is the danger the fight presents. Fatigue is the load.
    /// </summary>
    public sealed class PacingMeters
    {
        private float attackHeat;
        private float damageHeat;
        private float telegraphHeat;
        private float defenseHeat;
        private float surroundedSeconds;
        private float choiceHeat;

        public float Intensity { get; private set; }

        public float Tension { get; private set; }

        public float Fatigue { get; private set; }

        public void Reset()
        {
            this.Intensity = 0f;
            this.Tension = 0f;
            this.Fatigue = 0f;
            this.attackHeat = 0f;
            this.damageHeat = 0f;
            this.telegraphHeat = 0f;
            this.defenseHeat = 0f;
            this.surroundedSeconds = 0f;
            this.choiceHeat = 0f;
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

        public void NoteTelegraph(bool allowsThreat)
        {
            if (!allowsThreat)
            {
                return;
            }

            this.telegraphHeat += 1f;
        }

        public void NoteDefense(bool allowsThreat)
        {
            if (!allowsThreat)
            {
                return;
            }

            this.defenseHeat += 1f;
        }

        public void NoteChoice()
        {
            this.choiceHeat += 1f;
        }

        public void Tick(
            float deltaTime,
            bool allowsThreat,
            in PacingObservation observation,
            float healthFraction,
            RoomPacingSettings settings)
        {
            var resolved = settings.ResolveUnset();
            deltaTime = Mathf.Max(0f, deltaTime);
            var surrounded = allowsThreat
                && observation.SurroundingEnemies >= resolved.SurroundCountForDuration;
            if (surrounded)
            {
                this.surroundedSeconds += deltaTime;
            }

            var memory = Mathf.Exp(-resolved.ThreatMemoryDecayPerSecond * deltaTime);
            var intensityTarget = 0f;
            var tensionTarget = 0f;
            if (allowsThreat)
            {
                intensityTarget = this.IntensityTarget(observation.SurroundingEnemies, resolved);
                tensionTarget = this.TensionTarget(observation.EliteOrBossPresent, healthFraction, resolved);
            }

            var fatigueTarget = this.FatigueTarget(allowsThreat, resolved);
            this.Ease(deltaTime, resolved, intensityTarget, tensionTarget, fatigueTarget);
            this.Decay(memory, surrounded);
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

        private float IntensityTarget(int surroundingEnemies, RoomPacingSettings settings)
        {
            var attacks = Saturate(this.attackHeat, settings.AttackHeatSaturation) * settings.AttackWeight;
            var tells = Saturate(this.telegraphHeat, settings.TelegraphHeatSaturation) * settings.TelegraphWeight;
            var crowd = Saturate(Mathf.Max(0, surroundingEnemies), settings.SurroundSaturation) * settings.SurroundWeight;
            var duration = Saturate(this.surroundedSeconds, settings.SurroundedDurationSaturation) * settings.SurroundedDurationWeight;
            var defense = Saturate(this.defenseHeat, settings.DefenseHeatSaturation) * settings.DefenseWeight;
            return Mathf.Clamp01(attacks + tells + crowd + duration + defense);
        }

        private float TensionTarget(bool eliteOrBossPresent, float healthFraction, RoomPacingSettings settings)
        {
            var damage = Saturate(this.damageHeat, settings.DamageHeatSaturation) * settings.DamageWeight;
            var elite = eliteOrBossPresent ? settings.EliteWeight : 0f;
            var lowHealth = LowHealthCurve(healthFraction, settings.LowHealthExponent) * settings.LowHealthWeight;
            return Mathf.Clamp01(damage + elite + lowHealth);
        }

        private float FatigueTarget(bool allowsThreat, RoomPacingSettings settings)
        {
            var choice = Saturate(this.choiceHeat, 1f) * settings.FatigueChoiceWeight;
            if (!allowsThreat)
            {
                return Mathf.Clamp01(choice);
            }

            var defense = Saturate(this.defenseHeat, settings.DefenseHeatSaturation) * settings.FatigueDefenseWeight;
            var tells = Saturate(this.telegraphHeat, settings.TelegraphHeatSaturation) * settings.FatigueTelegraphWeight;
            var duration = Saturate(this.surroundedSeconds, settings.SurroundedDurationSaturation) * settings.FatigueSurroundedWeight;
            return Mathf.Clamp01(defense + tells + duration + choice);
        }

        private void Ease(
            float deltaTime,
            RoomPacingSettings settings,
            float intensityTarget,
            float tensionTarget,
            float fatigueTarget)
        {
            this.Intensity = Move(this.Intensity, intensityTarget, deltaTime, settings);
            this.Tension = Move(this.Tension, tensionTarget, deltaTime, settings);
            this.Fatigue = Move(this.Fatigue, fatigueTarget, deltaTime, settings);
        }

        private static float Move(float current, float target, float deltaTime, RoomPacingSettings settings)
        {
            var rate = target > current ? settings.IntensityRisePerSecond : settings.IntensityDecayPerSecond;
            return Mathf.MoveTowards(current, target, rate * deltaTime);
        }

        private void Decay(float memory, bool surrounded)
        {
            this.attackHeat *= memory;
            this.damageHeat *= memory;
            this.telegraphHeat *= memory;
            this.defenseHeat *= memory;
            this.choiceHeat *= memory;
            if (!surrounded)
            {
                this.surroundedSeconds *= memory;
            }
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

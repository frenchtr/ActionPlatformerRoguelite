using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Which player behavior is the loudest contributor to tension right now.
    /// </summary>
    public enum TensionBehavior
    {
        None,
        Spacing,
        Retreat,
        Dodge,
        Block,
        Hesitation,
        Heal,
        Flight,
    }

    /// <summary>
    /// Intensity, tension, and fatigue for one run. They share a rise and a decay.
    /// Safe rooms add no combat pressure. Decay still runs.
    /// </summary>
    public sealed class PacingMeters
    {
        private const float ShortAttackWindow = 2f;
        private const float LongAttackWindow = 8f;
        private const float DodgeWindow = 3f;
        private const float DodgeMinimum = 2f;
        private const float HesitationRateRatio = 0.5f;
        private const float HesitationMinimumRate = 0.25f;
        private const float FlightHoldSeconds = 1.25f;
        private const float BlockHoldSeconds = 0.4f;
        private const float SpacingSaturation = 3f;
        private const float RetreatSaturation = 1.5f;
        private const float DodgeSaturation = 3f;
        private const float BlockSaturation = 1.2f;
        private const float HesitationSaturation = 1f;
        private const float HealSaturation = 1f;
        private const float FlightSaturation = 3f;
        private const float AwayMoveThreshold = 0.2f;
        private const float SpacingEpsilon = 0.05f;

        private readonly List<float> attackTimes = new List<float>();
        private readonly List<float> dashTimes = new List<float>();

        private float attackHeat;
        private float telegraphHeat;
        private float defenseHeat;
        private float surroundedSeconds;
        private float choiceHeat;
        private float spacingHeat;
        private float retreatHeat;
        private float blockSeconds;
        private float awaySeconds;
        private float healHeat;
        private float now;
        private float previousDistance;
        private bool hadNearest;

        public float Intensity { get; private set; }

        public float Tension { get; private set; }

        public float Fatigue { get; private set; }

        public TensionBehavior Behavior { get; private set; }

        public void Reset()
        {
            this.Intensity = 0f;
            this.Tension = 0f;
            this.Fatigue = 0f;
            this.Behavior = TensionBehavior.None;
            this.attackHeat = 0f;
            this.telegraphHeat = 0f;
            this.defenseHeat = 0f;
            this.surroundedSeconds = 0f;
            this.choiceHeat = 0f;
            this.spacingHeat = 0f;
            this.retreatHeat = 0f;
            this.blockSeconds = 0f;
            this.awaySeconds = 0f;
            this.healHeat = 0f;
            this.now = 0f;
            this.previousDistance = 0f;
            this.hadNearest = false;
            this.attackTimes.Clear();
            this.dashTimes.Clear();
        }

        public void NoteAttack(bool allowsThreat)
        {
            if (!allowsThreat)
            {
                return;
            }

            this.attackHeat += 1f;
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

        public void NoteHeal(float healthBefore, bool allowsThreat)
        {
            if (!allowsThreat)
            {
                return;
            }

            var early = Mathf.Clamp01(healthBefore);
            if (early <= 0f)
            {
                return;
            }

            this.healHeat += early;
        }

        public void NoteChoice()
        {
            this.choiceHeat += 1f;
        }

        public void Tick(float deltaTime, bool allowsThreat, in PacingObservation observation, RoomPacingSettings settings)
        {
            var resolved = settings.ResolveUnset();
            deltaTime = Mathf.Max(0f, deltaTime);
            this.now += deltaTime;

            var surrounded = allowsThreat
                && observation.SurroundingEnemies >= resolved.SurroundCountForDuration;
            if (surrounded)
            {
                this.surroundedSeconds += deltaTime;
            }

            if (allowsThreat)
            {
                this.ReadBehavior(deltaTime, observation);
            }
            else
            {
                this.hadNearest = false;
            }

            var memory = Mathf.Exp(-resolved.ThreatMemoryDecayPerSecond * deltaTime);
            var intensityTarget = 0f;
            var tensionTarget = 0f;
            var behavior = TensionBehavior.None;
            if (allowsThreat)
            {
                intensityTarget = this.IntensityTarget(observation.SurroundingEnemies, resolved);
                tensionTarget = this.TensionTarget(observation, resolved, out behavior);
            }

            var fatigueTarget = this.FatigueTarget(allowsThreat, resolved);
            this.Ease(deltaTime, resolved, intensityTarget, tensionTarget, fatigueTarget);
            this.Behavior = allowsThreat ? behavior : TensionBehavior.None;
            this.Decay(memory, surrounded, allowsThreat && this.IsMovingAway(observation), allowsThreat && observation.BlockHeld);
        }

        private void ReadBehavior(float deltaTime, in PacingObservation observation)
        {
            if (observation.DashDown)
            {
                this.dashTimes.Add(this.now);
            }

            if (observation.AttackDown)
            {
                this.attackTimes.Add(this.now);
            }

            if (observation.BackstepDown)
            {
                this.retreatHeat += 1f;
            }

            if (observation.HasNearest && this.hadNearest && observation.NearestDistance > this.previousDistance + SpacingEpsilon)
            {
                this.spacingHeat += observation.NearestDistance - this.previousDistance;
            }

            if (this.IsMovingAway(observation))
            {
                this.retreatHeat += deltaTime;
                this.awaySeconds += deltaTime;
            }

            if (observation.BlockHeld)
            {
                this.blockSeconds += deltaTime;
            }

            this.hadNearest = observation.HasNearest;
            this.previousDistance = observation.NearestDistance;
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

        private float TensionTarget(in PacingObservation observation, RoomPacingSettings settings, out TensionBehavior behavior)
        {
            var spacing = Saturate(this.spacingHeat, SpacingSaturation);
            var retreat = Saturate(this.retreatHeat, RetreatSaturation);
            var flight = this.awaySeconds >= FlightHoldSeconds
                ? Saturate(this.awaySeconds, FlightSaturation)
                : 0f;

            var dashes = CountSince(this.dashTimes, this.now, DodgeWindow, prune: true);
            var attacksInDodgeWindow = CountSince(this.attackTimes, this.now, DodgeWindow, prune: false);
            var dodge = dashes >= DodgeMinimum && dashes > attacksInDodgeWindow
                ? Saturate(dashes - attacksInDodgeWindow, DodgeSaturation)
                : 0f;

            var shortAttacks = CountSince(this.attackTimes, this.now, ShortAttackWindow, prune: false);
            var block = this.blockSeconds >= BlockHoldSeconds && shortAttacks == 0
                ? Saturate(this.blockSeconds, BlockSaturation)
                : 0f;

            var longAttacks = CountSince(this.attackTimes, this.now, LongAttackWindow, prune: true);
            var shortRate = shortAttacks / ShortAttackWindow;
            var longRate = longAttacks / LongAttackWindow;
            var near = observation.HasNearest && observation.NearestDistance <= settings.SurroundRadius;
            var hesitation = near
                && longRate >= HesitationMinimumRate
                && shortRate < longRate * HesitationRateRatio
                ? Saturate(longRate - shortRate, HesitationSaturation)
                : 0f;

            var heal = Saturate(this.healHeat, HealSaturation);

            var spacingScore = spacing * settings.TensionSpacingWeight;
            var retreatScore = retreat * settings.TensionRetreatWeight;
            var dodgeScore = dodge * settings.TensionDodgeWeight;
            var blockScore = block * settings.TensionBlockWeight;
            var hesitationScore = hesitation * settings.TensionHesitationWeight;
            var healScore = heal * settings.TensionHealWeight;
            var flightScore = flight * settings.TensionFlightWeight;

            behavior = Loudest(
                flightScore,
                healScore,
                retreatScore,
                dodgeScore,
                blockScore,
                hesitationScore,
                spacingScore);
            return Mathf.Clamp01(
                spacingScore + retreatScore + dodgeScore + blockScore + hesitationScore + healScore + flightScore);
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

        private void Decay(float memory, bool surrounded, bool movingAway, bool blocking)
        {
            this.attackHeat *= memory;
            this.telegraphHeat *= memory;
            this.defenseHeat *= memory;
            this.choiceHeat *= memory;
            this.spacingHeat *= memory;
            this.retreatHeat *= memory;
            this.healHeat *= memory;
            if (!surrounded)
            {
                this.surroundedSeconds *= memory;
            }

            if (!movingAway)
            {
                this.awaySeconds *= memory;
            }

            if (!blocking)
            {
                this.blockSeconds *= memory;
            }
        }

        private bool IsMovingAway(in PacingObservation observation)
        {
            if (!observation.HasNearest || Mathf.Abs(observation.MoveX) < AwayMoveThreshold)
            {
                return false;
            }

            if (Mathf.Abs(observation.NearestOffsetX) < SpacingEpsilon)
            {
                return false;
            }

            return Mathf.Sign(observation.MoveX) != Mathf.Sign(observation.NearestOffsetX);
        }

        private static TensionBehavior Loudest(
            float flight,
            float heal,
            float retreat,
            float dodge,
            float block,
            float hesitation,
            float spacing)
        {
            var best = 0f;
            var behavior = TensionBehavior.None;
            Consider(flight, TensionBehavior.Flight, ref best, ref behavior);
            Consider(heal, TensionBehavior.Heal, ref best, ref behavior);
            Consider(retreat, TensionBehavior.Retreat, ref best, ref behavior);
            Consider(dodge, TensionBehavior.Dodge, ref best, ref behavior);
            Consider(block, TensionBehavior.Block, ref best, ref behavior);
            Consider(hesitation, TensionBehavior.Hesitation, ref best, ref behavior);
            Consider(spacing, TensionBehavior.Spacing, ref best, ref behavior);
            return behavior;
        }

        private static void Consider(float score, TensionBehavior candidate, ref float best, ref TensionBehavior behavior)
        {
            if (score > best)
            {
                best = score;
                behavior = candidate;
            }
        }

        private static int CountSince(List<float> times, float now, float window, bool prune)
        {
            var cutoff = now - window;
            var count = 0;
            for (var i = times.Count - 1; i >= 0; i--)
            {
                if (times[i] < cutoff)
                {
                    if (prune)
                    {
                        times.RemoveAt(i);
                    }

                    continue;
                }

                count++;
            }

            return count;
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

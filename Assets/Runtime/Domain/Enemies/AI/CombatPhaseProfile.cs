using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    [Serializable]
    public sealed class CombatPhaseEntry
    {
        [SerializeField]
        private CombatPhase phase = CombatPhase.PhaseOne;

        [Range(0f, 1f)]
        [SerializeField]
        private float healthThreshold = 1f;

        [SerializeField]
        private float tempoScale = 1f;

        [SerializeField]
        private float restScale = 1f;

        [SerializeField]
        private float damageScale = 1f;

        [SerializeField]
        private float chargeDistanceScale = 1f;

        [Min(1)]
        [SerializeField]
        private int comboSwipes = 2;

        [Min(2)]
        [SerializeField]
        private int barrageZones = 4;

        [Min(1)]
        [SerializeField]
        private int beamSweeps = 1;

        [Min(1)]
        [SerializeField]
        private int jumpSlams = 1;

        [Min(1)]
        [SerializeField]
        private int warpFollowUps = 1;

        public CombatPhaseEntry()
        {
        }

        public CombatPhaseEntry(
            CombatPhase phase,
            float healthThreshold,
            float tempoScale,
            float restScale,
            float damageScale,
            float chargeDistanceScale = 1f,
            int comboSwipes = 2,
            int barrageZones = 4,
            int beamSweeps = 1,
            int jumpSlams = 1,
            int warpFollowUps = 1)
        {
            this.phase = phase;
            this.healthThreshold = healthThreshold;
            this.tempoScale = tempoScale;
            this.restScale = restScale;
            this.damageScale = damageScale;
            this.chargeDistanceScale = chargeDistanceScale;
            this.comboSwipes = comboSwipes;
            this.barrageZones = barrageZones;
            this.beamSweeps = beamSweeps;
            this.jumpSlams = jumpSlams;
            this.warpFollowUps = warpFollowUps;
        }

        public CombatPhase Phase => this.phase;

        public float HealthThreshold => this.healthThreshold;

        public float TempoScale => Mathf.Max(0.1f, this.tempoScale);

        public float RestScale => Mathf.Max(0f, this.restScale);

        public float DamageScale => Mathf.Max(0.1f, this.damageScale);

        public float ChargeDistanceScale => Mathf.Max(0.1f, this.chargeDistanceScale);

        public int ComboSwipes => Mathf.Max(1, this.comboSwipes);

        public int BarrageZones => Mathf.Max(2, this.barrageZones);

        public int BeamSweeps => Mathf.Max(1, this.beamSweeps);

        public int JumpSlams => Mathf.Max(1, this.jumpSlams);

        public int WarpFollowUps => Mathf.Max(1, this.warpFollowUps);
    }

    /// <summary>
    /// Entity-configured phase scaling profile read by <see cref="CombatPhaseSensor"/> and combat verbs.
    /// Phases must be ordered by descending <see cref="CombatPhaseEntry.HealthThreshold"/>.
    /// </summary>
    public sealed class CombatPhaseProfile : MonoBehaviour
    {
        [SerializeField]
        private float baseRecoveryRestDuration = 1f;

        [SerializeField]
        private List<CombatPhaseEntry> phases = CreateFlatDefaults();

        private int currentIndex;

        public float BaseRecoveryRestDuration => Mathf.Max(0f, this.baseRecoveryRestDuration);

        public IReadOnlyList<CombatPhaseEntry> Phases => this.phases;

        public int CurrentIndex => this.currentIndex;

        public CombatPhaseEntry CurrentEntry
        {
            get
            {
                if (this.phases == null || this.phases.Count == 0)
                {
                    return DefaultEntry;
                }

                var index = Mathf.Clamp(this.currentIndex, 0, this.phases.Count - 1);
                return this.phases[index] ?? DefaultEntry;
            }
        }

        public CombatPhase CurrentPhase => this.CurrentEntry.Phase;

        public float TempoScale => this.CurrentEntry.TempoScale;

        public float RestScale => this.CurrentEntry.RestScale;

        public float DamageScale => this.CurrentEntry.DamageScale;

        public float ChargeDistanceScale => this.CurrentEntry.ChargeDistanceScale;

        public int ComboSwipes => this.CurrentEntry.ComboSwipes;

        public int BarrageZones => this.CurrentEntry.BarrageZones;

        public int BeamSweeps => this.CurrentEntry.BeamSweeps;

        public int JumpSlams => this.CurrentEntry.JumpSlams;

        public int WarpFollowUps => this.CurrentEntry.WarpFollowUps;

        public float RecoveryRestDuration => this.BaseRecoveryRestDuration * this.RestScale;

        private static readonly CombatPhaseEntry DefaultEntry = new();

        public void Configure(float baseRestDuration, List<CombatPhaseEntry> phaseEntries)
        {
            this.baseRecoveryRestDuration = Mathf.Max(0f, baseRestDuration);
            this.phases = phaseEntries != null && phaseEntries.Count > 0 ? phaseEntries : CreateFlatDefaults();
            this.currentIndex = 0;
        }

        public CombatPhase EvaluateHealthRatio(float healthRatio)
        {
            this.currentIndex = ResolveIndex(healthRatio, this.phases);
            return this.CurrentPhase;
        }

        public static int ResolveIndex(float healthRatio, IReadOnlyList<CombatPhaseEntry> entries)
        {
            if (entries == null || entries.Count == 0)
            {
                return 0;
            }

            var clamped = Mathf.Clamp01(healthRatio);
            var index = 0;
            for (var i = 1; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry != null && clamped <= entry.HealthThreshold)
                {
                    index = i;
                }
            }

            return index;
        }

        public static List<CombatPhaseEntry> CreateBossDefaults()
        {
            return new List<CombatPhaseEntry>
            {
                new(CombatPhase.PhaseOne, 1f, 0.9f, 0.8f, 1f, 1f, 2, 4, 1, 1, 1),
                new(CombatPhase.PhaseTwo, 0.66f, 0.72f, 0.45f, 1.05f, 1.1f, 3, 5, 1, 1, 1),
                new(CombatPhase.PhaseThree, 0.33f, 0.55f, 0.2f, 1.15f, 1.2f, 4, 7, 2, 2, 2),
            };
        }

        public static List<CombatPhaseEntry> CreateEliteDefaults()
        {
            return new List<CombatPhaseEntry>
            {
                new(CombatPhase.PhaseOne, 1f, 1f, 1f, 1f, 1f, 2, 4, 1, 1, 1),
                new(CombatPhase.PhaseTwo, 0.5f, 0.82f, 0.65f, 1.1f, 1.1f, 3, 4, 1, 1, 1),
            };
        }

        public static List<CombatPhaseEntry> CreateFlatDefaults()
        {
            return new List<CombatPhaseEntry>
            {
                new(CombatPhase.PhaseOne, 1f, 1f, 1f, 1f, 1f, 1, 4, 1, 1, 1),
            };
        }
    }
}

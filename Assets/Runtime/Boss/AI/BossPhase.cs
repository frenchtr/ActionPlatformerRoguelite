using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// One stage of a fight. A phase becomes active once the boss's health ratio drops to
    /// <see cref="HealthThreshold"/> or below, and stays active until a later phase takes over.
    /// </summary>
    [Serializable]
    public sealed class BossPhase
    {
        [SerializeField]
        private string name = "Phase";

        [Tooltip("Active at or below this health ratio (1 = from the start).")]
        [Range(0f, 1f)]
        [SerializeField]
        private float healthThreshold = 1f;

        [Tooltip("Multiplier on telegraph and recovery durations. Lower is faster.")]
        [SerializeField]
        private float tempoScale = 1f;

        [Tooltip("Multiplier on the rest between attacks. Lower is faster.")]
        [SerializeField]
        private float restScale = 1f;

        [SerializeField]
        private float damageScale = 1f;

        [SerializeField]
        private float chargeDistanceScale = 1f;

        [Tooltip("Swipes in a multi slash.")]
        [Min(2)]
        [SerializeField]
        private int comboSwipes = 2;

        [Tooltip("Red zones in a slam barrage.")]
        [Min(2)]
        [SerializeField]
        private int barrageZones = 4;

        [Min(1)]
        [SerializeField]
        private int beamSweeps = 1;

        [Min(1)]
        [SerializeField]
        private int jumpSlams = 1;

        [Tooltip("Slashes that follow a warp.")]
        [Min(1)]
        [SerializeField]
        private int warpFollowUps = 1;

        public BossPhase()
        {
        }

        public BossPhase(
            string name,
            float healthThreshold,
            float tempoScale,
            float restScale,
            float damageScale,
            float chargeDistanceScale,
            int comboSwipes,
            int barrageZones,
            int beamSweeps,
            int jumpSlams,
            int warpFollowUps)
        {
            this.name = name;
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

        public string Name => this.name;

        public float HealthThreshold => this.healthThreshold;

        public float TempoScale => Mathf.Max(0.1f, this.tempoScale);

        public float RestScale => Mathf.Max(0f, this.restScale);

        public float DamageScale => this.damageScale;

        public float ChargeDistanceScale => this.chargeDistanceScale;

        public int ComboSwipes => Mathf.Max(2, this.comboSwipes);

        public int BarrageZones => Mathf.Max(2, this.barrageZones);

        public int BeamSweeps => Mathf.Max(1, this.beamSweeps);

        public int JumpSlams => Mathf.Max(1, this.jumpSlams);

        public int WarpFollowUps => Mathf.Max(1, this.warpFollowUps);

        /// <summary>
        /// Starts deliberate and gets faster, harder and busier as health drops.
        /// </summary>
        public static List<BossPhase> CreateBossDefaults()
        {
            return new List<BossPhase>
            {
                new("Opening", 1f, 0.9f, 0.8f, 1f, 1f, 2, 4, 1, 1, 1),
                new("Pressure", 0.66f, 0.72f, 0.45f, 1.05f, 1.1f, 3, 5, 1, 1, 1),
                new("Frenzy", 0.33f, 0.55f, 0.2f, 1.15f, 1.2f, 4, 7, 2, 2, 2),
            };
        }

        /// <summary>
        /// A single flat phase for enemies that should not escalate.
        /// </summary>
        public static List<BossPhase> CreateFlat()
        {
            return new List<BossPhase> { new("Steady", 1f, 1f, 1f, 1f, 1f, 2, 4, 1, 1, 1) };
        }
    }
}

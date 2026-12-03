using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Data describing when one attack is a good idea. A profile is a utility scorer:
    /// a hard distance gate, an ideal band where the move is at full strength, and a few
    /// situational multipliers. In a Behavior graph each profile corresponds to a branch
    /// guarded by distance conditions.
    /// </summary>
    [Serializable]
    public sealed class BossMoveProfile
    {
        private const float EdgeScore = 0.25f;

        [SerializeField]
        private BossAttackKind kind;

        [Tooltip("Base weight. Zero disables the move.")]
        [SerializeField]
        private float weight = 1f;

        [Tooltip("Never chosen when the player is closer than this.")]
        [SerializeField]
        private float minDistance;

        [Tooltip("Never chosen when the player is farther than this.")]
        [SerializeField]
        private float maxDistance = 999f;

        [Tooltip("Full strength between idealMinDistance and idealMaxDistance, fading toward the gates outside.")]
        [SerializeField]
        private float idealMinDistance;

        [SerializeField]
        private float idealMaxDistance = 999f;

        [Tooltip("Not available before this phase index.")]
        [SerializeField]
        private int minPhase;

        [Tooltip("Added to the weight for every phase index the boss has reached.")]
        [SerializeField]
        private float weightPerPhase;

        [Tooltip("Multiplier applied while the player is well above the boss.")]
        [SerializeField]
        private float elevatedMultiplier = 1f;

        [Tooltip("Extra multiplier at full corneredness (player against a wall). 1 = ignore.")]
        [SerializeField]
        private float corneredMultiplier = 1f;

        public BossMoveProfile()
        {
        }

        public BossMoveProfile(
            BossAttackKind kind,
            float weight,
            float minDistance,
            float maxDistance,
            float idealMinDistance,
            float idealMaxDistance,
            int minPhase = 0,
            float weightPerPhase = 0f,
            float elevatedMultiplier = 1f,
            float corneredMultiplier = 1f)
        {
            this.kind = kind;
            this.weight = weight;
            this.minDistance = minDistance;
            this.maxDistance = maxDistance;
            this.idealMinDistance = idealMinDistance;
            this.idealMaxDistance = idealMaxDistance;
            this.minPhase = minPhase;
            this.weightPerPhase = weightPerPhase;
            this.elevatedMultiplier = elevatedMultiplier;
            this.corneredMultiplier = corneredMultiplier;
        }

        public BossAttackKind Kind => this.kind;

        public float Score(in BossSituation situation)
        {
            if (situation.PhaseIndex < this.minPhase)
            {
                return 0f;
            }

            var distance = situation.HorizontalDistance;
            if (distance < this.minDistance || distance > this.maxDistance)
            {
                return 0f;
            }

            var score = Mathf.Max(0f, this.weight + (this.weightPerPhase * situation.PhaseIndex));
            score *= this.RangeFit(distance);

            if (situation.PlayerElevated)
            {
                score *= this.elevatedMultiplier;
            }

            score *= Mathf.Lerp(1f, this.corneredMultiplier, situation.PlayerCorneredness);
            return score;
        }

        public static List<BossMoveProfile> CreateBossDefaults()
        {
            return new List<BossMoveProfile>
            {
                // Point blank: combos and quick cuts.
                new(BossAttackKind.MultiSlash, 4f, 0f, 6f, 0f, 3f, 0, 0.3f),
                new(BossAttackKind.Slash, 3f, 0f, 4.5f, 0f, 2.2f, 0, -0.5f),
                // Out of slash range but inside charge range: close the gap with a charge.
                new(BossAttackKind.Charge, 4f, 3.5f, 16f, 5f, 13f, 0, 0.1f, 0.6f, 1.4f),
                // Mid range area denial.
                new(BossAttackKind.Slam, 2f, 1.5f, 10f, 3f, 8f, 0, 0f, 1.3f),
                new(BossAttackKind.JumpSlam, 2f, 4f, 40f, 6f, 20f, 0, 0.2f, 0.8f),
                // Anywhere: fill the room with red.
                new(BossAttackKind.SlamBarrage, 1.2f, 0f, 999f, 0f, 999f, 0, 0.7f, 1.5f, 1.2f),
                // Outside everything: teleport in or fire across the room.
                new(BossAttackKind.Warp, 3f, 7f, 999f, 10f, 999f, 0, 0.2f),
                new(BossAttackKind.Beam, 3f, 7f, 999f, 9f, 999f, 0, 0.3f, 0.25f, 1.3f),
            };
        }

        private float RangeFit(float distance)
        {
            if (distance < this.idealMinDistance && this.idealMinDistance > this.minDistance)
            {
                var t = Mathf.InverseLerp(this.minDistance, this.idealMinDistance, distance);
                return Mathf.Lerp(EdgeScore, 1f, t);
            }

            if (distance > this.idealMaxDistance && this.maxDistance > this.idealMaxDistance)
            {
                var t = Mathf.InverseLerp(this.maxDistance, this.idealMaxDistance, distance);
                return Mathf.Lerp(EdgeScore, 1f, t);
            }

            return 1f;
        }
    }
}

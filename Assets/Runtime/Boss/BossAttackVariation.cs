using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Weighted attack picker for the boss. Favors the attack the combat graph asked for,
    /// leans on gap-closers when the player is far and on melee when they are close,
    /// escalates toward the showy attacks in phase two, and never repeats the previous attack.
    /// </summary>
    public sealed class BossAttackVariation
    {
        public const float NearDistance = 3.5f;
        public const float FarDistance = 8f;
        public const float RequestedBonus = 1.5f;

        private static readonly BossAttackKind[] Kinds =
        {
            BossAttackKind.Slash,
            BossAttackKind.Slam,
            BossAttackKind.Charge,
            BossAttackKind.MultiSlash,
            BossAttackKind.SlamBarrage,
            BossAttackKind.Warp,
            BossAttackKind.JumpSlam,
            BossAttackKind.Beam,
        };

        // Order matches Kinds.
        private static readonly float[] PhaseOneWeights = { 3f, 2f, 2f, 2f, 1f, 1f, 2f, 1f };
        private static readonly float[] PhaseTwoWeights = { 1f, 1f, 2f, 3f, 3f, 2f, 2f, 3f };

        private readonly Func<float> nextRandom;
        private BossAttackKind? last;
        private BossAttackKind? beforeLast;

        public BossAttackVariation(Func<float> nextRandom = null)
        {
            this.nextRandom = nextRandom ?? (() => UnityEngine.Random.value);
        }

        public BossAttackKind Resolve(BossAttackKind requested, bool isPhaseTwo, float distanceToPlayer)
        {
            var baseWeights = isPhaseTwo ? PhaseTwoWeights : PhaseOneWeights;
            var weights = new float[Kinds.Length];
            var total = 0f;

            for (var i = 0; i < Kinds.Length; i++)
            {
                var kind = Kinds[i];
                var weight = baseWeights[i] * DistanceScale(kind, distanceToPlayer);

                if (kind == requested)
                {
                    weight *= RequestedBonus;
                }

                if (this.last == kind)
                {
                    weight = 0f;
                }
                else if (this.beforeLast == kind)
                {
                    weight *= 0.5f;
                }

                weights[i] = weight;
                total += weight;
            }

            var chosen = requested;
            if (total > 0f)
            {
                var roll = Mathf.Clamp01(this.nextRandom()) * total;
                for (var i = 0; i < Kinds.Length; i++)
                {
                    roll -= weights[i];
                    if (roll <= 0f && weights[i] > 0f)
                    {
                        chosen = Kinds[i];
                        break;
                    }

                    if (i == Kinds.Length - 1)
                    {
                        chosen = LastPositive(weights);
                    }
                }
            }

            this.beforeLast = this.last;
            this.last = chosen;
            return chosen;
        }

        private static BossAttackKind LastPositive(float[] weights)
        {
            for (var i = weights.Length - 1; i >= 0; i--)
            {
                if (weights[i] > 0f)
                {
                    return Kinds[i];
                }
            }

            return Kinds[0];
        }

        private static float DistanceScale(BossAttackKind kind, float distance)
        {
            if (distance >= FarDistance)
            {
                return kind switch
                {
                    BossAttackKind.Charge => 2f,
                    BossAttackKind.Beam => 2f,
                    BossAttackKind.JumpSlam => 2f,
                    BossAttackKind.Warp => 1.5f,
                    BossAttackKind.Slash => 0.25f,
                    BossAttackKind.MultiSlash => 0.5f,
                    _ => 1f,
                };
            }

            if (distance <= NearDistance)
            {
                return kind switch
                {
                    BossAttackKind.Slash => 1.5f,
                    BossAttackKind.MultiSlash => 1.5f,
                    BossAttackKind.Charge => 0.5f,
                    BossAttackKind.Beam => 0.5f,
                    _ => 1f,
                };
            }

            return 1f;
        }
    }
}

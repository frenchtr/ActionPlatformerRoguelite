using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// One telegraph/active/recovery beat of an attack. Timing scales are relative to the
    /// base timings configured for <see cref="Kind"/> on the controller.
    /// </summary>
    public readonly struct BossAttackStep
    {
        public BossAttackStep(
            BossAttackKind kind,
            float telegraphScale = 1f,
            float recoveryScale = 1f,
            bool lunge = false)
        {
            this.Kind = kind;
            this.TelegraphScale = telegraphScale;
            this.RecoveryScale = recoveryScale;
            this.Lunge = lunge;
        }

        public BossAttackKind Kind { get; }

        public float TelegraphScale { get; }

        public float RecoveryScale { get; }

        public bool Lunge { get; }
    }

    /// <summary>
    /// Expands a chosen attack into the ordered steps the controller runs back to back.
    /// Pure logic.
    /// </summary>
    public static class BossAttackPlan
    {
        public static BossAttackStep[] Build(BossAttackKind kind, bool isPhaseTwo)
        {
            switch (kind)
            {
                case BossAttackKind.MultiSlash:
                    return isPhaseTwo
                        ? new[]
                        {
                            new BossAttackStep(BossAttackKind.Slash, 1f, 0.3f, true),
                            new BossAttackStep(BossAttackKind.Slash, 0.55f, 0.3f, true),
                            new BossAttackStep(BossAttackKind.Slash, 0.55f, 1f, true),
                        }
                        : new[]
                        {
                            new BossAttackStep(BossAttackKind.Slash, 1f, 0.3f, true),
                            new BossAttackStep(BossAttackKind.Slash, 0.6f, 1f, true),
                        };
                case BossAttackKind.Warp:
                    return isPhaseTwo
                        ? new[]
                        {
                            new BossAttackStep(BossAttackKind.Warp),
                            new BossAttackStep(BossAttackKind.Slash, 0.55f, 0.3f),
                            new BossAttackStep(BossAttackKind.Slash, 0.55f, 1f),
                        }
                        : new[]
                        {
                            new BossAttackStep(BossAttackKind.Warp),
                            new BossAttackStep(BossAttackKind.Slash, 0.7f, 1f),
                        };
                case BossAttackKind.Beam:
                    return isPhaseTwo
                        ? new[]
                        {
                            new BossAttackStep(BossAttackKind.Beam, 1f, 0.4f),
                            new BossAttackStep(BossAttackKind.Beam, 0.55f, 1f),
                        }
                        : new[] { new BossAttackStep(BossAttackKind.Beam) };
                case BossAttackKind.JumpSlam:
                    return isPhaseTwo
                        ? new[]
                        {
                            new BossAttackStep(BossAttackKind.JumpSlam, 1f, 0.5f),
                            new BossAttackStep(BossAttackKind.JumpSlam, 0.55f, 1f),
                        }
                        : new[] { new BossAttackStep(BossAttackKind.JumpSlam) };
                default:
                    return new[] { new BossAttackStep(kind) };
            }
        }
    }

    /// <summary>
    /// Picks the x positions of a barrage: the first zone targets the player, the rest are
    /// spread one per slot across the arena so there are always safe gaps.
    /// </summary>
    public static class BossBarrageLayout
    {
        public static float[] Build(float minX, float maxX, int count, float targetX, Func<float> nextRandom)
        {
            count = Mathf.Max(1, count);
            var xs = new float[count];
            xs[0] = Mathf.Clamp(targetX, minX, maxX);

            var others = count - 1;
            if (others == 0)
            {
                return xs;
            }

            var slot = (maxX - minX) / others;
            for (var i = 0; i < others; i++)
            {
                var center = minX + (slot * (i + 0.5f));
                var jitter = (nextRandom() - 0.5f) * slot * 0.6f;
                xs[i + 1] = Mathf.Clamp(center + jitter, minX, maxX);
            }

            return xs;
        }
    }
}

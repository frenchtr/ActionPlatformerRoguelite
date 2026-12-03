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
        public static BossAttackStep[] Build(BossAttackKind kind, BossPhase phase)
        {
            switch (kind)
            {
                case BossAttackKind.MultiSlash:
                {
                    var count = phase.ComboSwipes;
                    var steps = new BossAttackStep[count];
                    for (var i = 0; i < count; i++)
                    {
                        steps[i] = new BossAttackStep(
                            BossAttackKind.Slash,
                            i == 0 ? 1f : 0.6f,
                            i == count - 1 ? 1f : 0.3f,
                            true);
                    }

                    return steps;
                }
                case BossAttackKind.Warp:
                {
                    var count = phase.WarpFollowUps;
                    var steps = new BossAttackStep[count + 1];
                    steps[0] = new BossAttackStep(BossAttackKind.Warp);
                    for (var i = 0; i < count; i++)
                    {
                        steps[i + 1] = new BossAttackStep(
                            BossAttackKind.Slash,
                            i == 0 ? 0.7f : 0.55f,
                            i == count - 1 ? 1f : 0.3f);
                    }

                    return steps;
                }
                case BossAttackKind.Beam:
                    return Repeat(BossAttackKind.Beam, phase.BeamSweeps, 0.4f);
                case BossAttackKind.JumpSlam:
                    return Repeat(BossAttackKind.JumpSlam, phase.JumpSlams, 0.5f);
                default:
                    return new[] { new BossAttackStep(kind) };
            }
        }

        private static BossAttackStep[] Repeat(BossAttackKind kind, int count, float chainRecoveryScale)
        {
            var steps = new BossAttackStep[count];
            for (var i = 0; i < count; i++)
            {
                steps[i] = new BossAttackStep(
                    kind,
                    i == 0 ? 1f : 0.55f,
                    i == count - 1 ? 1f : chainRecoveryScale);
            }

            return steps;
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

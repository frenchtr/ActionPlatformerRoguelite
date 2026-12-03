using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Remaps the attack requested by the combat graph so the boss is not strictly predictable.
    /// Keeps the requested attack most of the time, swaps it otherwise, and never lets the
    /// same attack run three times in a row.
    /// </summary>
    public sealed class BossAttackVariation
    {
        public const float PhaseOneKeepChance = 0.65f;
        public const float PhaseTwoKeepChance = 0.4f;

        private static readonly BossAttackKind[] AllKinds =
        {
            BossAttackKind.Slash,
            BossAttackKind.Slam,
            BossAttackKind.Charge,
        };

        private readonly Func<float> nextRandom;
        private BossAttackKind? last;
        private BossAttackKind? beforeLast;

        public BossAttackVariation(Func<float> nextRandom = null)
        {
            this.nextRandom = nextRandom ?? (() => UnityEngine.Random.value);
        }

        public BossAttackKind Resolve(BossAttackKind requested, bool isPhaseTwo)
        {
            var keepChance = isPhaseTwo ? PhaseTwoKeepChance : PhaseOneKeepChance;
            var chosen = requested;

            if (this.nextRandom() >= keepChance)
            {
                chosen = this.PickOther(requested);
            }

            if (this.last == chosen && this.beforeLast == chosen)
            {
                chosen = this.PickOther(chosen);
            }

            this.beforeLast = this.last;
            this.last = chosen;
            return chosen;
        }

        private BossAttackKind PickOther(BossAttackKind excluded)
        {
            var index = Mathf.Clamp((int)(this.nextRandom() * (AllKinds.Length - 1)), 0, AllKinds.Length - 2);
            var seen = 0;
            for (var i = 0; i < AllKinds.Length; i++)
            {
                if (AllKinds[i] == excluded)
                {
                    continue;
                }

                if (seen == index)
                {
                    return AllKinds[i];
                }

                seen++;
            }

            return excluded;
        }
    }
}

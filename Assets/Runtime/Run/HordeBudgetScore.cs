using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Turns one horde's hits and clear time into a budget step.
    /// A clean fast clear takes the full step up. A messy slow clear takes the full step down.
    /// A middling fight holds the cap where it is.
    /// </summary>
    public static class HordeBudgetScore
    {
        public const int OpeningCap = 8;

        /// <summary>Smallest horde purse. Matches the teaching fight so a rough run still fields a wave.</summary>
        public const int FloorCap = 3;

        public const int FullCreditStep = 5;

        public const float UnmitigatedWeight = 1f;

        public const float HoldBlockWeight = 0.75f;

        public const float TimedBlockWeight = 0f;

        /// <summary>Weighted hits that zero the hit score. Eight clean hits, or a few more blocked ones.</summary>
        public const float HitLoadForNoCredit = 8f;

        public const float OpeningExpectedSeconds = 50f;

        /// <summary>At or under this fraction of the expected duration, time credit is full.</summary>
        public const float FullCreditTimeRatio = 0.75f;

        /// <summary>At or over this fraction of the expected duration, time credit is none.</summary>
        public const float NoCreditTimeRatio = 1.75f;

        public const float ExpectedTimeScore = 0.5f;

        public const float HitScoreWeight = 0.75f;

        public const float TimeScoreWeight = 0.25f;

        /// <summary>
        /// Scales with the cap that fight spent, so a larger horde is allowed longer.
        /// </summary>
        public static float ExpectedSeconds(int fightCap)
        {
            var cap = fightCap > 0 ? fightCap : OpeningCap;
            return OpeningExpectedSeconds * (cap / (float)OpeningCap);
        }

        public static float HitScore(float weightedHits)
        {
            if (HitLoadForNoCredit <= 0f)
            {
                return 1f;
            }

            var load = weightedHits > 0f ? weightedHits : 0f;
            return 1f - Mathf.Clamp01(load / HitLoadForNoCredit);
        }

        /// <summary>
        /// Full credit when the clear is clearly fast, none when it runs long, and
        /// <see cref="ExpectedTimeScore"/> when the clear lands on the expected duration.
        /// </summary>
        public static float TimeScore(float clearSeconds, int fightCap)
        {
            var expected = ExpectedSeconds(fightCap);
            if (expected <= 0f)
            {
                return 1f;
            }

            var ratio = clearSeconds <= 0f ? 0f : clearSeconds / expected;
            if (ratio <= FullCreditTimeRatio)
            {
                return 1f;
            }

            if (ratio >= NoCreditTimeRatio)
            {
                return 0f;
            }

            if (ratio <= 1f)
            {
                var towardExpected = (ratio - FullCreditTimeRatio) / (1f - FullCreditTimeRatio);
                return 1f - ((1f - ExpectedTimeScore) * towardExpected);
            }

            var towardNone = (ratio - 1f) / (NoCreditTimeRatio - 1f);
            return ExpectedTimeScore * (1f - towardNone);
        }

        public static float Performance(float weightedHits, float clearSeconds, int fightCap)
        {
            var hit = HitScore(weightedHits);
            var time = TimeScore(clearSeconds, fightCap);
            return Mathf.Clamp01((HitScoreWeight * hit) + (TimeScoreWeight * time));
        }

        /// <summary>
        /// Full credit is <see cref="FullCreditStep"/> up. No credit is the same step down.
        /// Performance of <c>0.5</c> holds.
        /// </summary>
        public static int Step(float performance)
        {
            var centered = (Mathf.Clamp01(performance) - 0.5f) * 2f;
            return Mathf.RoundToInt(centered * FullCreditStep);
        }

        /// <summary>
        /// Moves the purse by <see cref="Step"/>. The floor holds. Nothing stops a further rise.
        /// </summary>
        public static int Adjust(int cap, float performance)
        {
            var current = cap > 0 ? cap : FloorCap;
            var step = Step(performance);
            if (step > 0 && current > int.MaxValue - step)
            {
                return current;
            }

            var next = current + step;
            if (next < FloorCap)
            {
                return FloorCap;
            }

            return next;
        }
    }
}

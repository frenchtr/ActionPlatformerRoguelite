using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Run-wide horde spend cap. Starts low and rises after each horde from that fight's sample.
    /// Elites, the boss, and rooms that never arm a horde do not feed it.
    /// </summary>
    public static class HordeBudgetPace
    {
        private static int cap = HordeBudgetScore.OpeningCap;
        private static bool sampling;
        private static int sampleFightCap = HordeBudgetScore.OpeningCap;
        private static float weightedHits;
        private static float startedAt;

        public static int Cap => cap;

        public static bool IsSampling => sampling;

        public static float HitLoad => sampling ? weightedHits : 0f;

        public static void Reset()
        {
            cap = HordeBudgetScore.OpeningCap;
            sampling = false;
            sampleFightCap = HordeBudgetScore.OpeningCap;
            weightedHits = 0f;
            startedAt = 0f;
        }

        /// <summary>
        /// Authored room maximum of 0 spends <see cref="Cap"/>. A positive authoring spends the lower of the two,
        /// so TeachingHorde's tighter cap stays tighter.
        /// </summary>
        public static int ResolveSpendCap(int authoredMaximum)
        {
            if (authoredMaximum <= 0)
            {
                return cap;
            }

            return authoredMaximum < cap ? authoredMaximum : cap;
        }

        public static void BeginSample(int fightCap)
        {
            BeginSample(fightCap, Time.time);
        }

        public static void BeginSample(int fightCap, float now)
        {
            sampling = true;
            sampleFightCap = fightCap > 0 ? fightCap : HordeBudgetScore.OpeningCap;
            weightedHits = 0f;
            startedAt = now;
        }

        public static void NoteUnmitigated()
        {
            AddHit(HordeBudgetScore.UnmitigatedWeight);
        }

        public static void NoteHoldBlock()
        {
            AddHit(HordeBudgetScore.HoldBlockWeight);
        }

        public static void NoteTimedBlock()
        {
            AddHit(HordeBudgetScore.TimedBlockWeight);
        }

        /// <summary>
        /// Drops an open sample without moving the cap. Used when the cleared room is not a horde.
        /// </summary>
        public static void DiscardSample()
        {
            sampling = false;
            weightedHits = 0f;
        }

        public static bool TryCompleteSample(float now)
        {
            if (!sampling)
            {
                return false;
            }

            var seconds = now - startedAt;
            if (seconds < 0f)
            {
                seconds = 0f;
            }

            var performance = HordeBudgetScore.Performance(weightedHits, seconds, sampleFightCap);
            sampling = false;
            weightedHits = 0f;
            cap = HordeBudgetScore.Raise(cap, performance);
            return true;
        }

        private static void AddHit(float weight)
        {
            if (!sampling || weight <= 0f)
            {
                return;
            }

            weightedHits += weight;
        }
    }
}

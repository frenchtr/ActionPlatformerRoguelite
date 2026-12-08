using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Run-wide horde purse. Starts low and moves up or down after each horde from that fight's sample.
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
        /// Drops an open sample without moving the cap.
        /// </summary>
        public static void DiscardSample()
        {
            sampling = false;
            weightedHits = 0f;
        }

        /// <summary>
        /// Points the shared purse at <see cref="Cap"/> and fills it, so the next horde and the budget bar show the same number.
        /// </summary>
        public static void ApplyWallet(EncounterBudget wallet)
        {
            if (wallet == null)
            {
                return;
            }

            wallet.SetCeiling(cap);
            wallet.Fill();
        }

        /// <summary>
        /// Gives elites and the boss the full purse. Does not change <see cref="Cap"/>.
        /// </summary>
        public static void ReleaseWallet(EncounterBudget wallet)
        {
            if (wallet == null)
            {
                return;
            }

            wallet.SetCeiling(EncounterBudget.DefaultCeiling);
            wallet.Fill();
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

            var hits = weightedHits;
            var performance = HordeBudgetScore.Performance(hits, seconds, sampleFightCap);
            sampling = false;
            weightedHits = 0f;
            var before = cap;
            cap = HordeBudgetScore.Adjust(before, performance);
            Debug.Log($"[HordeBudget] {before} → {cap} after {hits:0.00} hits in {seconds:0.0}s");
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

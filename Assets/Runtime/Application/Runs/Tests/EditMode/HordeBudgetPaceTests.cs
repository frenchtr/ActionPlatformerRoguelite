using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs
{
    public sealed class HordeBudgetPaceTests
    {
        [SetUp]
        public void ResetPace()
        {
            HordeBudgetPace.Reset();
        }

        [TearDown]
        public void ClearPace()
        {
            HordeBudgetPace.Reset();
        }

        [Test]
        public void OpeningCap_IsLow()
        {
            Assert.That(HordeBudgetPace.Cap, Is.EqualTo(HordeBudgetScore.OpeningCap));
            Assert.That(HordeBudgetScore.OpeningCap, Is.EqualTo(8));
            Assert.That(HordeBudgetScore.OpeningCap, Is.LessThan(EncounterBudget.DefaultCeiling));
        }

        [Test]
        public void CleanFastClear_AddsTheFullStep()
        {
            HordeBudgetPace.BeginSample(HordeBudgetPace.Cap, 0f);

            Assert.That(HordeBudgetPace.TryCompleteSample(0f), Is.True);
            Assert.That(HordeBudgetPace.Cap, Is.EqualTo(HordeBudgetScore.OpeningCap + HordeBudgetScore.FullCreditStep));
        }

        [Test]
        public void Step_RisesOnACleanFight_AndFallsOnAMessyOne()
        {
            Assert.That(HordeBudgetScore.Step(1f), Is.EqualTo(HordeBudgetScore.FullCreditStep));
            Assert.That(HordeBudgetScore.Step(0.5f), Is.EqualTo(0));
            Assert.That(HordeBudgetScore.Step(0f), Is.EqualTo(-HordeBudgetScore.FullCreditStep));
        }

        [Test]
        public void MessySlowClear_DropsTheCap()
        {
            var fightCap = HordeBudgetPace.Cap;
            HordeBudgetPace.BeginSample(fightCap, 0f);
            for (var i = 0; i < HordeBudgetScore.HitLoadForNoCredit; i++)
            {
                HordeBudgetPace.NoteUnmitigated();
            }

            var slow = HordeBudgetScore.ExpectedSeconds(fightCap) * HordeBudgetScore.NoCreditTimeRatio;
            Assert.That(HordeBudgetPace.TryCompleteSample(slow), Is.True);
            Assert.That(HordeBudgetPace.Cap, Is.EqualTo(HordeBudgetScore.OpeningCap - HordeBudgetScore.FullCreditStep));
            Assert.That(HordeBudgetPace.Cap, Is.EqualTo(HordeBudgetScore.FloorCap));
        }

        [Test]
        public void HoldBlock_WeighsLessThanACleanHit_AndTimedBlockWeighsNothing()
        {
            HordeBudgetPace.BeginSample(HordeBudgetPace.Cap, 0f);
            HordeBudgetPace.NoteHoldBlock();
            Assert.That(HordeBudgetPace.HitLoad, Is.EqualTo(HordeBudgetScore.HoldBlockWeight).Within(0.0001f));
            Assert.That(HordeBudgetScore.HoldBlockWeight, Is.EqualTo(0.75f).Within(0.0001f));

            HordeBudgetPace.NoteTimedBlock();
            Assert.That(HordeBudgetPace.HitLoad, Is.EqualTo(HordeBudgetScore.HoldBlockWeight).Within(0.0001f));
            Assert.That(HordeBudgetScore.TimedBlockWeight, Is.EqualTo(0f));

            HordeBudgetPace.NoteUnmitigated();
            Assert.That(
                HordeBudgetPace.HitLoad,
                Is.EqualTo(HordeBudgetScore.HoldBlockWeight + HordeBudgetScore.UnmitigatedWeight).Within(0.0001f));
        }

        [Test]
        public void HitsOutsideASample_DoNotLoadTheNextFight()
        {
            HordeBudgetPace.NoteUnmitigated();
            HordeBudgetPace.NoteHoldBlock();
            HordeBudgetPace.NoteTimedBlock();
            Assert.That(HordeBudgetPace.IsSampling, Is.False);
            Assert.That(HordeBudgetPace.HitLoad, Is.EqualTo(0f));
            Assert.That(HordeBudgetPace.TryCompleteSample(0f), Is.False);
            Assert.That(HordeBudgetPace.Cap, Is.EqualTo(HordeBudgetScore.OpeningCap));

            HordeBudgetPace.BeginSample(HordeBudgetPace.Cap, 0f);
            Assert.That(HordeBudgetPace.HitLoad, Is.EqualTo(0f));
        }

        [Test]
        public void ExpectedDuration_IsPartialTimeCredit_AndScalesWithTheFightCap()
        {
            Assert.That(HordeBudgetScore.ExpectedSeconds(8), Is.EqualTo(30f).Within(0.0001f));
            Assert.That(HordeBudgetScore.ExpectedSeconds(16), Is.EqualTo(60f).Within(0.0001f));
            Assert.That(
                HordeBudgetScore.TimeScore(HordeBudgetScore.ExpectedSeconds(8), 8),
                Is.EqualTo(HordeBudgetScore.ExpectedTimeScore).Within(0.0001f));
            Assert.That(
                HordeBudgetScore.TimeScore(HordeBudgetScore.ExpectedSeconds(8) * 0.75f, 8),
                Is.EqualTo(1f).Within(0.0001f));
            Assert.That(
                HordeBudgetScore.TimeScore(HordeBudgetScore.ExpectedSeconds(8) * 1.75f, 8),
                Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void AuthoredMaximum_UsesTheLowerOfTheRoomAndThePace()
        {
            Assert.That(HordeBudgetPace.ResolveSpendCap(0), Is.EqualTo(8));
            Assert.That(HordeBudgetPace.ResolveSpendCap(3), Is.EqualTo(3));
            Assert.That(HordeBudgetPace.ResolveSpendCap(40), Is.EqualTo(8));

            HordeBudgetPace.BeginSample(8, 0f);
            HordeBudgetPace.TryCompleteSample(0f);

            Assert.That(HordeBudgetPace.Cap, Is.EqualTo(13));
            Assert.That(HordeBudgetPace.ResolveSpendCap(0), Is.EqualTo(13));
            Assert.That(HordeBudgetPace.ResolveSpendCap(3), Is.EqualTo(3));
            Assert.That(HordeBudgetPace.ResolveSpendCap(40), Is.EqualTo(13));
        }

        [Test]
        public void RoughClear_LowersACapThatAlreadyRose()
        {
            HordeBudgetPace.BeginSample(8, 0f);
            HordeBudgetPace.TryCompleteSample(0f);
            Assert.That(HordeBudgetPace.Cap, Is.EqualTo(13));

            var fightCap = HordeBudgetPace.Cap;
            HordeBudgetPace.BeginSample(fightCap, 0f);
            for (var i = 0; i < HordeBudgetScore.HitLoadForNoCredit; i++)
            {
                HordeBudgetPace.NoteUnmitigated();
            }

            var slow = HordeBudgetScore.ExpectedSeconds(fightCap) * HordeBudgetScore.NoCreditTimeRatio;
            HordeBudgetPace.TryCompleteSample(slow);
            Assert.That(HordeBudgetPace.Cap, Is.EqualTo(13 - HordeBudgetScore.FullCreditStep));
        }

        [Test]
        public void RepeatedRoughClears_StopAtTheFloor()
        {
            for (var i = 0; i < 3; i++)
            {
                var fightCap = HordeBudgetPace.Cap;
                HordeBudgetPace.BeginSample(fightCap, 0f);
                for (var hit = 0; hit < HordeBudgetScore.HitLoadForNoCredit; hit++)
                {
                    HordeBudgetPace.NoteUnmitigated();
                }

                var slow = HordeBudgetScore.ExpectedSeconds(fightCap) * HordeBudgetScore.NoCreditTimeRatio;
                Assert.That(HordeBudgetPace.TryCompleteSample(slow), Is.True);
            }

            Assert.That(HordeBudgetPace.Cap, Is.EqualTo(HordeBudgetScore.FloorCap));
        }

        [Test]
        public void EliteSchedule_KeepsThePacePurse_AndAClearMovesIt()
        {
            var root = new GameObject("ElitePace");
            root.SetActive(false);
            var director = root.AddComponent<EliteEncounterDirector>();
            try
            {
                typeof(EliteEncounterDirector)
                    .GetMethod("BuildSchedule", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(director, null);

                var armed = new EncounterBudgetDebugSnapshot();
                director.CopyBudgetDebug(armed);
                Assert.That(armed.WalletCeiling, Is.EqualTo(HordeBudgetScore.OpeningCap));
                Assert.That(armed.WalletCurrent, Is.EqualTo(HordeBudgetScore.OpeningCap));
                Assert.That(armed.RoomMaximum, Is.EqualTo(HordeBudgetScore.OpeningCap));
                Assert.That(HordeBudgetPace.IsSampling, Is.True);
                Assert.That(HordeBudgetPace.Cap, Is.EqualTo(HordeBudgetScore.OpeningCap));

                typeof(EliteEncounterDirector)
                    .GetMethod("OnClearedPublished", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(director, null);

                var cleared = new EncounterBudgetDebugSnapshot();
                director.CopyBudgetDebug(cleared);
                Assert.That(
                    HordeBudgetPace.Cap,
                    Is.EqualTo(HordeBudgetScore.OpeningCap + HordeBudgetScore.FullCreditStep));
                Assert.That(cleared.WalletCeiling, Is.EqualTo(HordeBudgetPace.Cap));
                Assert.That(cleared.WalletCurrent, Is.EqualTo(HordeBudgetPace.Cap));
            }
            finally
            {
                Object.DestroyImmediate(root);
                HordeBudgetPace.Reset();
            }
        }

        [Test]
        public void CleanClears_KeepRaisingPastTheOldWallet()
        {
            var guard = 0;
            while (HordeBudgetPace.Cap <= EncounterBudget.DefaultCeiling && guard < 8)
            {
                var before = HordeBudgetPace.Cap;
                HordeBudgetPace.BeginSample(before, 0f);
                Assert.That(HordeBudgetPace.TryCompleteSample(0f), Is.True);
                Assert.That(HordeBudgetPace.Cap, Is.EqualTo(before + HordeBudgetScore.FullCreditStep));
                guard++;
            }

            Assert.That(HordeBudgetPace.Cap, Is.GreaterThan(EncounterBudget.DefaultCeiling));
        }

        [Test]
        public void Director_AppliesThePaceCap_WhenTheScheduleIsBuilt()
        {
            var uncapped = this.BuildDirector(authoredMaximum: 0);
            var authored = this.BuildDirector(authoredMaximum: 3);
            try
            {
                Assert.That(this.ReadMaximum(uncapped), Is.EqualTo(HordeBudgetScore.OpeningCap));
                Assert.That(HordeBudgetPace.IsSampling, Is.True);
                var armed = new EncounterBudgetDebugSnapshot();
                uncapped.CopyBudgetDebug(armed);
                Assert.That(armed.WalletCeiling, Is.EqualTo(HordeBudgetScore.OpeningCap));
                Assert.That(armed.WalletCurrent, Is.EqualTo(HordeBudgetScore.OpeningCap));

                HordeBudgetPace.Reset();
                Assert.That(this.ReadMaximum(authored), Is.EqualTo(3));
            }
            finally
            {
                Object.DestroyImmediate(uncapped.gameObject);
                Object.DestroyImmediate(authored.gameObject);
                HordeBudgetPace.Reset();
            }
        }

        [Test]
        public void Reset_ReturnsToTheOpeningCap_AndDropsTheSample()
        {
            HordeBudgetPace.BeginSample(8, 0f);
            HordeBudgetPace.NoteUnmitigated();
            HordeBudgetPace.TryCompleteSample(0f);
            HordeBudgetPace.BeginSample(HordeBudgetPace.Cap, 4f);
            HordeBudgetPace.NoteHoldBlock();

            HordeBudgetPace.Reset();

            Assert.That(HordeBudgetPace.Cap, Is.EqualTo(HordeBudgetScore.OpeningCap));
            Assert.That(HordeBudgetPace.IsSampling, Is.False);
            Assert.That(HordeBudgetPace.HitLoad, Is.EqualTo(0f));
            Assert.That(HordeBudgetPace.TryCompleteSample(10f), Is.False);
        }

        [Test]
        public void ClearingTheHorde_WritesTheNewCapOntoTheWallet()
        {
            var director = this.BuildDirector(authoredMaximum: 0);
            try
            {
                var before = new EncounterBudgetDebugSnapshot();
                director.CopyBudgetDebug(before);
                Assert.That(before.WalletCeiling, Is.EqualTo(HordeBudgetScore.OpeningCap));

                typeof(RoomWaveDirector)
                    .GetMethod("OnClearedPublished", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(director, null);

                var after = new EncounterBudgetDebugSnapshot();
                director.CopyBudgetDebug(after);
                Assert.That(
                    HordeBudgetPace.Cap,
                    Is.EqualTo(HordeBudgetScore.OpeningCap + HordeBudgetScore.FullCreditStep));
                Assert.That(after.WalletCeiling, Is.EqualTo(HordeBudgetPace.Cap));
                Assert.That(after.WalletCurrent, Is.EqualTo(HordeBudgetPace.Cap));
            }
            finally
            {
                Object.DestroyImmediate(director.gameObject);
                HordeBudgetPace.Reset();
            }
        }

        private RoomWaveDirector BuildDirector(int authoredMaximum)
        {
            var root = new GameObject("PaceDirector");
            root.SetActive(false);
            var director = root.AddComponent<RoomWaveDirector>();
            typeof(RoomWaveDirector)
                .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(director, null);
            typeof(RoomWaveDirector)
                .GetField("maximumBudget", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(director, authoredMaximum);
            typeof(RoomWaveDirector)
                .GetMethod("BuildSchedule", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(director, null);
            return director;
        }

        private int ReadMaximum(RoomWaveDirector director)
        {
            return (int)typeof(RoomWaveDirector)
                .GetField("maximumBudget", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(director);
        }
    }
}

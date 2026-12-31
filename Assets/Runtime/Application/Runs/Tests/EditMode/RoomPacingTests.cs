using System;
using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using Random = System.Random;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs
{
    public sealed class RoomPacingTests
    {
        private const int SweepSeeds = 400;

        [TearDown]
        public void TearDown()
        {
            RunPacingDebug.Reset();
        }

        [Test]
        public void LowHealth_RaisesRest_AndPicksItMoreOften()
        {
            var recipe = this.CreateRecipe(
                new RunRoomTypePool(RoomType.Horde, 52f, "Combat_01"),
                new RunRoomTypePool(RoomType.Elite, 10f, "Elite"),
                new RunRoomTypePool(RoomType.Shop, 14f, "Shop"),
                new RunRoomTypePool(RoomType.Rest, 24f, "Rest"));
            try
            {
                var baseline = EncounterChainBuilder.CopyBaseWeights(recipe);
                var scored = (float[])baseline.Clone();
                var lowHealth = Portrait(health: 0f);
                RoomOfferUtility.Apply(scored, lowHealth, RoomPacingSettings.Default);

                Assert.That(scored[(int)RoomType.Rest], Is.GreaterThan(baseline[(int)RoomType.Rest]));
                Assert.That(scored[(int)RoomType.Shop], Is.EqualTo(baseline[(int)RoomType.Shop]));
                Assert.That(
                    CountPicks(scored, RoomType.Rest),
                    Is.GreaterThan(CountPicks(baseline, RoomType.Rest)));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void LowMana_RaisesRest_AndMissingManaDoesNot()
        {
            var recipe = this.CreateRecipe(
                new RunRoomTypePool(RoomType.Horde, 52f, "Combat_01"),
                new RunRoomTypePool(RoomType.Shop, 14f, "Shop"),
                new RunRoomTypePool(RoomType.Rest, 24f, "Rest"));
            try
            {
                Assert.That(RoomOfferUtility.ResolveVitalFraction(present: false, fraction: 0f), Is.EqualTo(1f));

                var baseline = EncounterChainBuilder.CopyBaseWeights(recipe);
                var missing = (float[])baseline.Clone();
                RoomOfferUtility.Apply(missing, Portrait(mana: 1f), RoomPacingSettings.Default);
                Assert.That(missing[(int)RoomType.Rest], Is.EqualTo(baseline[(int)RoomType.Rest]));

                var lowMana = (float[])baseline.Clone();
                RoomOfferUtility.Apply(lowMana, Portrait(mana: 0f), RoomPacingSettings.Default);
                Assert.That(lowMana[(int)RoomType.Rest], Is.EqualTo(48f));
                Assert.That(lowMana[(int)RoomType.Horde], Is.EqualTo(baseline[(int)RoomType.Horde]));
                Assert.That(
                    CountPicks(lowMana, RoomType.Rest),
                    Is.GreaterThan(CountPicks(baseline, RoomType.Rest)));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void HighGold_RaisesShop_AndPicksItMoreOften()
        {
            var recipe = this.CreateRecipe(
                new RunRoomTypePool(RoomType.Horde, 52f, "Combat_01"),
                new RunRoomTypePool(RoomType.Elite, 10f, "Elite"),
                new RunRoomTypePool(RoomType.Shop, 14f, "Shop"),
                new RunRoomTypePool(RoomType.Rest, 24f, "Rest"));
            try
            {
                var baseline = EncounterChainBuilder.CopyBaseWeights(recipe);
                var scored = (float[])baseline.Clone();
                RoomOfferUtility.Apply(scored, Portrait(gold: 90), RoomPacingSettings.Default);

                Assert.That(scored[(int)RoomType.Shop], Is.EqualTo(24.5f).Within(0.0001f));
                Assert.That(scored[(int)RoomType.Rest], Is.EqualTo(baseline[(int)RoomType.Rest]));
                Assert.That(
                    CountPicks(scored, RoomType.Shop),
                    Is.GreaterThan(CountPicks(baseline, RoomType.Shop)));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void ConsecutiveFights_LowerHorde_AndRaiseEventAndCrossroads()
        {
            var settings = RoomPacingSettings.Default;
            var none = RoomOfferUtility.Multiplier(RoomType.Horde, Portrait(), settings);
            var one = RoomOfferUtility.Multiplier(RoomType.Horde, Portrait(fights: 1), settings);
            var two = RoomOfferUtility.Multiplier(RoomType.Horde, Portrait(fights: 2), settings);

            Assert.That(none, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(one, Is.EqualTo(1f / 1.35f).Within(0.0001f));
            Assert.That(two, Is.LessThan(one));
            Assert.That(
                RoomOfferUtility.Multiplier(RoomType.Elite, Portrait(fights: 2), settings),
                Is.EqualTo(1f).Within(0.0001f));
            Assert.That(
                RoomOfferUtility.Multiplier(RoomType.Rest, Portrait(fights: 2), settings),
                Is.EqualTo(RoomOfferUtility.Multiplier(RoomType.Rest, Portrait(), settings)));
            Assert.That(
                RoomOfferUtility.Multiplier(RoomType.Shop, Portrait(fights: 2), settings),
                Is.EqualTo(RoomOfferUtility.Multiplier(RoomType.Shop, Portrait(), settings)));
            Assert.That(
                RoomOfferUtility.Multiplier(RoomType.Event, Portrait(fights: 2), settings),
                Is.GreaterThan(RoomOfferUtility.Multiplier(RoomType.Event, Portrait(), settings)));
        }

        [Test]
        public void PenalizedType_StaysUntilADifferentTypeIsCleared()
        {
            var session = new RunPacingSession(RoomPacingSettings.Default);
            session.NoteEntered(RoomType.Horde);
            var during = session.ToPortrait(1f, 1f, 0);
            Assert.That(
                RoomOfferUtility.Multiplier(RoomType.Horde, during, RoomPacingSettings.Default),
                Is.EqualTo(0.4f).Within(0.0001f));

            session.NoteCleared(RoomType.Horde);
            Assert.That(session.HasPenalty, Is.True);
            Assert.That(session.PenalizedType, Is.EqualTo(RoomType.Horde));

            session.NoteCleared(RoomType.Shop);
            Assert.That(session.HasPenalty, Is.False);
            var after = session.ToPortrait(1f, 1f, 0);
            Assert.That(
                RoomOfferUtility.Multiplier(RoomType.Horde, after, RoomPacingSettings.Default),
                Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void Meters_ScoreTheNextRoom_AndDoNotZeroAFight()
        {
            var settings = RoomPacingSettings.Default;
            var hot = Portrait(intensity: 1f);
            var fight = RoomOfferUtility.Multiplier(RoomType.Horde, hot, settings);

            Assert.That(fight, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(fight, Is.GreaterThan(0f));
            Assert.That(RoomOfferUtility.Multiplier(RoomType.Elite, hot, settings), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(RoomOfferUtility.Multiplier(RoomType.Rest, hot, settings), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(RoomOfferUtility.Multiplier(RoomType.Shop, hot, settings), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(RoomOfferUtility.Multiplier(RoomType.Event, hot, settings), Is.EqualTo(2.25f).Within(0.0001f));
            Assert.That(
                RoomOfferUtility.Multiplier(RoomType.Crossroads, hot, settings),
                Is.EqualTo(2.25f).Within(0.0001f));

            var afraid = Portrait(tension: 1f, fatigue: 1f);
            Assert.That(RoomOfferUtility.Multiplier(RoomType.Rest, afraid, settings), Is.EqualTo(3f).Within(0.0001f));
            Assert.That(RoomOfferUtility.Multiplier(RoomType.Shop, afraid, settings), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(RoomOfferUtility.Multiplier(RoomType.Elite, afraid, settings), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(
                RoomOfferUtility.Multiplier(RoomType.Event, Portrait(intensity: 1f, fatigue: 1f), settings),
                Is.LessThan(RoomOfferUtility.Multiplier(RoomType.Event, hot, settings)));

            var weights = new float[System.Enum.GetValues(typeof(RoomType)).Length];
            RoomOfferUtility.Apply(weights, hot, settings);
            Assert.That(
                weights[(int)RoomType.Crossroads],
                Is.EqualTo(settings.CrossroadsOfferWeight).Within(0.0001f));
            Assert.That(weights[(int)RoomType.Crossroads], Is.GreaterThan(weights[(int)RoomType.Horde]));

            var streak = new float[weights.Length];
            RoomOfferUtility.Apply(streak, Portrait(fights: 3), settings);
            Assert.That(
                streak[(int)RoomType.Crossroads],
                Is.EqualTo(settings.CrossroadsOfferWeight).Within(0.0001f));
        }

        [Test]
        public void ScheduledEliteEventRestShop_AreNotRewritten()
        {
            var recipe = this.ReliefHeavyRecipe();
            try
            {
                AssertKeeps(recipe, RoomType.Elite);
                AssertKeeps(recipe, RoomType.Event);
                AssertKeeps(recipe, RoomType.Rest);
                AssertKeeps(recipe, RoomType.Shop);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void HordeBetweenRestAndShop_IsNotReplacedByAnotherReliefRoom()
        {
            var recipe = this.ReliefHeavyRecipe();
            try
            {
                var mids = new List<RoomType> { RoomType.Rest, RoomType.Horde, RoomType.Shop };
                AssertOnlyCrossroadsMayReplace(recipe, mids, nextMidIndex: 1);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void FourthConsecutiveRestOrShop_IsRejected()
        {
            var recipe = this.ReliefHeavyRecipe();
            try
            {
                var rests = new List<RoomType>
                {
                    RoomType.Rest,
                    RoomType.Rest,
                    RoomType.Rest,
                    RoomType.Horde,
                };
                AssertOnlyCrossroadsMayReplace(recipe, rests, nextMidIndex: 3);

                var shops = new List<RoomType>
                {
                    RoomType.Shop,
                    RoomType.Shop,
                    RoomType.Shop,
                    RoomType.Horde,
                };
                AssertOnlyCrossroadsMayReplace(recipe, shops, nextMidIndex: 3);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void RoomAfterCrossroads_IsLeftForTheSlate()
        {
            var recipe = this.ReliefHeavyRecipe();
            try
            {
                var mids = new List<RoomType>
                {
                    RoomType.Horde,
                    RoomType.Crossroads,
                    RoomType.Horde,
                };
                AssertNeverReplaces(recipe, mids, nextMidIndex: 2);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void ChainReplace_KeepsBossLastAndTrailingHome()
        {
            var recipe = this.ReliefHeavyRecipe();
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            try
            {
                var entries = new[]
                {
                    new EncounterChainEntry("Hub", RoomType.Home),
                    new EncounterChainEntry("Gate", RoomType.Gate),
                    new EncounterChainEntry("Combat_01", RoomType.Horde),
                    new EncounterChainEntry("Gate", RoomType.Gate),
                    new EncounterChainEntry("Combat_02", RoomType.Horde),
                    new EncounterChainEntry("Gate", RoomType.Gate),
                    new EncounterChainEntry("Combat_03", RoomType.Horde),
                    new EncounterChainEntry("Gate", RoomType.Gate),
                    new EncounterChainEntry("Boss", RoomType.Boss),
                    new EncounterChainEntry("Gate", RoomType.Gate),
                    new EncounterChainEntry("Hub", RoomType.Home),
                };
                definition.SetEntries(entries);
                var chain = new RunSequence(definition);
                var bossIndex = chain.FindFirstIndex(RoomType.Boss);
                var portrait = Portrait(health: 0f, intensity: 1f, fights: 2, penalty: true, penalized: RoomType.Horde);

                var replaced = false;
                for (var seed = 0; seed < 40 && !replaced; seed++)
                {
                    if (!NextRoomReliefPlanner.TryPlanFromChain(
                            chain,
                            currentChainIndex: 4,
                            portrait,
                            RoomPacingSettings.Default,
                            recipe,
                            runSeed: seed,
                            out var chainIndex,
                            out var roomType,
                            out var sceneName))
                    {
                        continue;
                    }

                    Assert.That(chainIndex, Is.EqualTo(6));
                    Assert.That(
                        roomType,
                        Is.EqualTo(RoomType.Rest)
                            .Or.EqualTo(RoomType.Shop)
                            .Or.EqualTo(RoomType.Event)
                            .Or.EqualTo(RoomType.Crossroads));
                    Assert.That(definition.TrySetEntry(chainIndex, new EncounterChainEntry(sceneName, roomType)), Is.True);
                    replaced = true;
                }

                Assert.That(replaced, Is.True, "expected pacing to retarget the next Horde");
                Assert.That(chain.GetRoomType(bossIndex), Is.EqualTo(RoomType.Boss));
                Assert.That(chain.GetSceneName(bossIndex), Is.EqualTo("Boss"));
                Assert.That(chain.GetRoomType(chain.Count - 1), Is.EqualTo(RoomType.Home));
                Assert.That(chain.FindFirstIndex(RoomType.Boss), Is.EqualTo(bossIndex));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void ClearingAFight_DoesNotDumpIntensity_AndAValleyResetsTheStreak()
        {
            var session = new RunPacingSession(RoomPacingSettings.Default);
            session.NoteEntered(RoomType.Horde);
            session.NoteAttack();
            session.Tick(1f, default);
            var during = session.Intensity;
            Assert.That(during, Is.GreaterThan(0f));

            session.NoteCleared(RoomType.Horde);
            Assert.That(session.Intensity, Is.EqualTo(during).Within(0.0001f));
            Assert.That(session.ConsecutiveFights, Is.EqualTo(1));
            Assert.That(session.ThreatAllowed, Is.False);

            session.NoteAttack();
            session.Tick(0.5f, new PacingObservation { SurroundingEnemies = 4 });
            Assert.That(session.Intensity, Is.LessThan(during));

            session.NoteCleared(RoomType.Rest);
            Assert.That(session.ConsecutiveFights, Is.EqualTo(0));

            session.NoteEntered(RoomType.Elite);
            session.NoteEntered(RoomType.Elite);
            session.NoteCleared(RoomType.Elite);
            session.NoteCleared(RoomType.Elite);
            session.NoteCleared(RoomType.Crossroads);
            Assert.That(session.ConsecutiveFights, Is.EqualTo(2));
        }

        [Test]
        public void Crossroads_OffersTheTwoHighestScores_AndBreaksTiesByRecipeThenEnum()
        {
            var recipe = this.CreateRecipe(
                new RunRoomTypePool(RoomType.Horde, 10f, "Horde_01"),
                new RunRoomTypePool(RoomType.Elite, 50f, "Elite"),
                new RunRoomTypePool(RoomType.Shop, 40f, "Shop"));
            try
            {
                EncounterChainBuilder.RankCrossroadsDestinations(
                    recipe,
                    RoomPacingPortrait.Neutral,
                    RoomPacingSettings.Default,
                    out var first,
                    out var second);
                Assert.That(first, Is.EqualTo(RoomType.Elite));
                Assert.That(second, Is.EqualTo(RoomType.Shop));

                EncounterChainBuilder.PickCrossroadsDestinations(
                    recipe,
                    new Random(3),
                    out _,
                    out _,
                    out var firstScene,
                    out var secondScene);
                Assert.That(firstScene, Is.Not.Null.And.Not.Empty);
                Assert.That(secondScene, Is.Not.Null.And.Not.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }

            var tied = this.CreateRecipe(
                new RunRoomTypePool(RoomType.Horde, 10f, "Horde_01"),
                new RunRoomTypePool(RoomType.Elite, 10f, "Elite"),
                new RunRoomTypePool(RoomType.Shop, 5f, "Shop"));
            try
            {
                EncounterChainBuilder.RankCrossroadsDestinations(
                    tied,
                    RoomPacingPortrait.Neutral,
                    RoomPacingSettings.Default,
                    out var first,
                    out var second);
                Assert.That(first, Is.EqualTo(RoomType.Horde));
                Assert.That(second, Is.EqualTo(RoomType.Elite));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tied);
            }
        }

        [Test]
        public void Format_ClampsTheIntensityCaption()
        {
            Assert.That(RunPacingDebug.Format(0.42f), Is.EqualTo("intensity 0.42"));
            Assert.That(RunPacingDebug.Format(1.4f), Is.EqualTo("intensity 1.00"));
            Assert.That(RunPacingDebug.Format(-0.25f), Is.EqualTo("intensity 0.00"));
            Assert.That(RunPacingDebug.FormatTension(0.42f), Is.EqualTo("tension 0.42"));
            Assert.That(RunPacingDebug.FormatTension(1.4f), Is.EqualTo("tension 1.00"));
            Assert.That(RunPacingDebug.FormatFatigue(1.2f), Is.EqualTo("fatigue 1.00"));

            var portrait = Portrait(health: 0.4f, mana: 0.8f, gold: 12, fights: 2);
            RunPacingDebug.Publish(portrait, RoomPacingSettings.Default);
            Assert.That(RunPacingDebug.Intensity, Is.EqualTo(0f));
            Assert.That(RunPacingDebug.Tension, Is.EqualTo(0f));
            Assert.That(
                RunPacingDebug.FormatReadings(RunPacingDebug.Portrait),
                Is.EqualTo("health 0.40 · mana 0.80 · gold 12 · fights 2 · last none"));
        }

        [Test]
        public void Director_KeepsEarlyElitesOut_AndFatigueLowersTheNextHorde()
        {
            var recipe = this.CreateRecipe(
                new RunRoomTypePool(RoomType.Horde, 52f, "Combat_01"),
                new RunRoomTypePool(RoomType.Elite, 10f, "Elite"),
                new RunRoomTypePool(RoomType.Rest, 24f, "Rest"));
            try
            {
                var director = new RoomPacingWeightDirector(RoomPacingSettings.Default);
                var opening = EncounterChainBuilder.CopyBaseWeights(recipe);
                director.ModifyWeights(Context(recipe, 0, new List<RoomType>()), opening);
                Assert.That(opening[(int)RoomType.Elite], Is.EqualTo(0f));

                var fresh = EncounterChainBuilder.CopyBaseWeights(recipe);
                var fatigued = (float[])fresh.Clone();
                var placed = new List<RoomType> { RoomType.Horde, RoomType.Horde, RoomType.Horde };
                director.ModifyWeights(Context(recipe, 3, new List<RoomType>()), fresh);
                director.ModifyWeights(Context(recipe, 3, placed), fatigued);
                Assert.That(fatigued[(int)RoomType.Horde], Is.LessThan(fresh[(int)RoomType.Horde]));
                Assert.That(fatigued[(int)RoomType.Elite], Is.EqualTo(0f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void PlacedRooms_CountTheFightStreak_AndSkipCrossroads()
        {
            var streak = RoomPacingPortrait.FromPlacedRooms(new[]
            {
                RoomType.Horde,
                RoomType.Horde,
                RoomType.Rest,
                RoomType.Horde,
            });
            Assert.That(streak.ConsecutiveFights, Is.EqualTo(1));
            Assert.That(streak.HasPenalty, Is.True);
            Assert.That(streak.PenalizedType, Is.EqualTo(RoomType.Horde));

            var across = RoomPacingPortrait.FromPlacedRooms(new[]
            {
                RoomType.Horde,
                RoomType.Crossroads,
                RoomType.Horde,
            });
            Assert.That(across.ConsecutiveFights, Is.EqualTo(2));
            Assert.That(across.PenalizedType, Is.EqualTo(RoomType.Horde));
            Assert.That(across.HealthFraction, Is.EqualTo(1f));
            Assert.That(across.Gold, Is.EqualTo(0));
        }

        [Test]
        public void Regenerate_RemembersTheSeedItUsed()
        {
            var recipe = this.CreateRecipe(new RunRoomTypePool(RoomType.Horde, 1f, "Combat_01"));
            recipe.SetMidRoomCount(3);
            recipe.SetSeed(42, true);
            var generator = new EncounterChainGenerator { Recipe = recipe };
            try
            {
                generator.Regenerate();
                Assert.That(generator.HasRunSeed, Is.True);
                Assert.That(generator.RunSeed, Is.EqualTo(42));
            }
            finally
            {
                if (generator.RuntimeDefinition != null)
                {
                    UnityEngine.Object.DestroyImmediate(generator.RuntimeDefinition);
                }

                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void UnsetInspectorSettings_UseTheDefaultPolicy()
        {
            var unset = default(RoomPacingSettings).ResolveUnset();
            Assert.That(unset.HealthRestWeight, Is.EqualTo(1.5f));
            Assert.That(unset.ManaRestWeight, Is.EqualTo(1f));
            Assert.That(unset.GoldHalfSaturation, Is.EqualTo(30f));
            Assert.That(unset.RepeatPenalty, Is.EqualTo(0.4f));
            Assert.That(unset.IntensityDecayPerSecond, Is.EqualTo(0.008f));
            Assert.That(unset.IntensityRisePerSecond, Is.EqualTo(0.5f));
            Assert.That(unset.CrossroadsOfferWeight, Is.EqualTo(20f));
            Assert.That(unset.FightIntensityFloor, Is.EqualTo(0.05f));
            Assert.That(unset.TelegraphWeight, Is.EqualTo(0.25f));
            Assert.That(unset.EventStreakWeight, Is.EqualTo(0.75f));
            Assert.That(unset.RestTensionWeight, Is.EqualTo(1f));

            var floorOff = RoomPacingSettings.Default;
            floorOff.fightIntensityFloor = 0f;
            Assert.That(floorOff.ResolveUnset().FightIntensityFloor, Is.EqualTo(0f));
        }

        private static void AssertKeeps(RunRoomSequenceRecipe recipe, RoomType scheduled)
        {
            var mids = new List<RoomType> { RoomType.Horde, RoomType.Horde, scheduled };
            var portrait = Portrait(health: 0f, intensity: 1f, fights: 3, penalty: true, penalized: RoomType.Horde);
            for (var seed = 0; seed < 15; seed++)
            {
                Assert.That(
                    NextRoomReliefPlanner.TryPlan(
                        mids,
                        nextMidIndex: 2,
                        portrait,
                        RoomPacingSettings.Default,
                        recipe,
                        new Random(seed),
                        out _,
                        out _),
                    Is.False,
                    $"rewrote a scheduled {scheduled} at seed {seed}");
            }
        }

        private static void AssertOnlyCrossroadsMayReplace(
            RunRoomSequenceRecipe recipe,
            List<RoomType> mids,
            int nextMidIndex)
        {
            var portrait = Portrait(health: 0f, intensity: 1f, fights: 4, penalty: true, penalized: RoomType.Horde);
            for (var seed = 0; seed < 15; seed++)
            {
                var replaced = NextRoomReliefPlanner.TryPlan(
                    mids,
                    nextMidIndex,
                    portrait,
                    RoomPacingSettings.Default,
                    recipe,
                    new Random(seed),
                    out var picked,
                    out _);
                if (!replaced)
                {
                    continue;
                }

                Assert.That(picked, Is.EqualTo(RoomType.Crossroads), $"seed {seed} replaced with {picked}");
            }
        }

        private static void AssertNeverReplaces(RunRoomSequenceRecipe recipe, List<RoomType> mids, int nextMidIndex)
        {
            var portrait = Portrait(health: 0f, intensity: 1f, fights: 4, penalty: true, penalized: RoomType.Horde);
            for (var seed = 0; seed < 15; seed++)
            {
                Assert.That(
                    NextRoomReliefPlanner.TryPlan(
                        mids,
                        nextMidIndex,
                        portrait,
                        RoomPacingSettings.Default,
                        recipe,
                        new Random(seed),
                        out var picked,
                        out _),
                    Is.False,
                    $"replaced with {picked} at seed {seed}");
            }
        }

        private static int CountPicks(float[] weights, RoomType wanted)
        {
            var mids = new List<RoomType> { RoomType.Horde, RoomType.Elite, RoomType.Horde };
            var wins = 0;
            for (var seed = 0; seed < SweepSeeds; seed++)
            {
                if (Sample(weights, mids, nextMidIndex: 2, new Random(seed), out var picked) && picked == wanted)
                {
                    wins++;
                }
            }

            return wins;
        }

        private static bool Sample(
            float[] weights,
            IReadOnlyList<RoomType> mids,
            int nextMidIndex,
            Random random,
            out RoomType picked)
        {
            var copy = (float[])weights.Clone();
            foreach (RoomType type in Enum.GetValues(typeof(RoomType)))
            {
                var index = (int)type;
                if ((uint)index >= (uint)copy.Length)
                {
                    continue;
                }

                if (!EncounterChainBuilder.IsReplacementLegal(mids, nextMidIndex, type))
                {
                    copy[index] = 0f;
                }
            }

            return EncounterChainBuilder.TrySamplePacedOffer(copy, random, out picked);
        }

        private static RoomPacingPortrait Portrait(
            float health = 1f,
            float mana = 1f,
            int gold = 0,
            float intensity = 0f,
            float tension = 0f,
            float fatigue = 0f,
            int fights = 0,
            bool penalty = false,
            RoomType penalized = default)
        {
            return new RoomPacingPortrait(
                health,
                mana,
                gold,
                intensity,
                tension,
                fatigue,
                fights,
                penalty,
                penalized);
        }

        private static RoomSequenceWeightContext Context(
            RunRoomSequenceRecipe recipe,
            int midIndex,
            List<RoomType> placed)
        {
            return new RoomSequenceWeightContext(recipe, midIndex, 12, placed, null);
        }

        private RunRoomSequenceRecipe ReliefHeavyRecipe()
        {
            return this.CreateRecipe(
                new RunRoomTypePool(RoomType.Horde, 1f, "Combat_01"),
                new RunRoomTypePool(RoomType.Elite, 1f, "Elite"),
                new RunRoomTypePool(RoomType.Shop, 100f, "Shop"),
                new RunRoomTypePool(RoomType.Rest, 100f, "Rest"),
                new RunRoomTypePool(RoomType.Event, 1f, "Event"));
        }

        private RunRoomSequenceRecipe CreateRecipe(params RunRoomTypePool[] pools)
        {
            var recipe = ScriptableObject.CreateInstance<RunRoomSequenceRecipe>();
            recipe.SetMidRoomCount(4);
            recipe.SetBookendScenes("Hub", "Gate", "Boss");
            recipe.SetMidRoomPools(pools);
            return recipe;
        }
    }
}

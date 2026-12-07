using System;
using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;
using Random = System.Random;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Run
{
    public sealed class HardStretchReliefTests
    {
        private const int SweepSeeds = 400;

        [Test]
        public void FullHealth_OrShortStreak_LeavesRecipeWeightsAndSameSeedPick()
        {
            var recipe = this.CreateRecipe(
                new RunRoomTypePool(RoomType.Horde, 52f, "Combat_01"),
                new RunRoomTypePool(RoomType.Elite, 10f, "Elite"),
                new RunRoomTypePool(RoomType.Shop, 14f, "Shop"),
                new RunRoomTypePool(RoomType.Rest, 24f, "Rest"));
            try
            {
                var settings = HardStretchReliefSettings.Default;
                var baseline = EncounterChainBuilder.CopyBaseWeights(recipe);
                var fullHealth = (float[])baseline.Clone();
                HardStretchRelief.ApplyWeights(fullHealth, consecutiveCombatRooms: 2, healthFraction: 1f, settings);
                Assert.That(fullHealth, Is.EqualTo(baseline));

                var shortStreak = (float[])baseline.Clone();
                HardStretchRelief.ApplyWeights(shortStreak, consecutiveCombatRooms: 1, healthFraction: 0f, settings);
                Assert.That(shortStreak, Is.EqualTo(baseline));

                var mids = CombatRun();
                for (var seed = 0; seed < 40; seed++)
                {
                    Assert.That(
                        Sample(baseline, mids, nextMidIndex: 2, new Random(seed), out var fromRecipe),
                        Is.True);
                    Assert.That(
                        Sample(fullHealth, mids, nextMidIndex: 2, new Random(seed), out var fromFull),
                        Is.True);
                    Assert.That(fromFull, Is.EqualTo(fromRecipe));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void HalfHealth_ScalesRestAndShopTogether()
        {
            var recipe = this.CreateRecipe(
                new RunRoomTypePool(RoomType.Horde, 52f, "Combat_01"),
                new RunRoomTypePool(RoomType.Shop, 14f, "Shop"),
                new RunRoomTypePool(RoomType.Rest, 24f, "Rest"));
            try
            {
                var weights = EncounterChainBuilder.CopyBaseWeights(recipe);
                HardStretchRelief.ApplyWeights(
                    weights,
                    consecutiveCombatRooms: 2,
                    healthFraction: 0.5f,
                    HardStretchReliefSettings.Default);

                Assert.That(weights[(int)RoomType.Horde], Is.EqualTo(52f));
                Assert.That(weights[(int)RoomType.Rest], Is.EqualTo(96f));
                Assert.That(weights[(int)RoomType.Shop], Is.EqualTo(56f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void MissingHealth_AfterTwoCombats_PicksRestOrShopMoreOftenOnTheSameSeeds()
        {
            var recipe = this.CreateRecipe(
                new RunRoomTypePool(RoomType.Horde, 52f, "Combat_01"),
                new RunRoomTypePool(RoomType.Elite, 10f, "Elite"),
                new RunRoomTypePool(RoomType.Shop, 14f, "Shop"),
                new RunRoomTypePool(RoomType.Rest, 24f, "Rest"));
            try
            {
                var mids = CombatRun();
                var baseline = EncounterChainBuilder.CopyBaseWeights(recipe);
                var settings = HardStretchReliefSettings.Default;
                var recipeWins = 0;
                var reliefWins = 0;

                for (var seed = 0; seed < SweepSeeds; seed++)
                {
                    if (Sample(baseline, mids, nextMidIndex: 2, new Random(seed), out var recipePick)
                        && recipePick is RoomType.Rest or RoomType.Shop)
                    {
                        recipeWins++;
                    }

                    if (NextRoomReliefPlanner.TryPlan(
                            mids,
                            nextMidIndex: 2,
                            consecutiveCombatRooms: 2,
                            healthFraction: 0.5f,
                            settings,
                            recipe,
                            new Random(seed),
                            out var reliefPick,
                            out _))
                    {
                        Assert.That(reliefPick, Is.EqualTo(RoomType.Rest).Or.EqualTo(RoomType.Shop));
                        reliefWins++;
                    }
                }

                Assert.That(reliefWins, Is.GreaterThan(recipeWins));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void ScheduledEliteEventRestShop_AreNotRewritten()
        {
            var recipe = this.ReliefHeavyRecipe();
            try
            {
                var settings = HardStretchReliefSettings.Default;
                AssertKeeps(recipe, settings, RoomType.Elite);
                AssertKeeps(recipe, settings, RoomType.Event);
                AssertKeeps(recipe, settings, RoomType.Rest);
                AssertKeeps(recipe, settings, RoomType.Shop);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void HordeBetweenRestAndShop_StaysHorde()
        {
            var recipe = this.ReliefHeavyRecipe();
            try
            {
                var mids = new List<RoomType> { RoomType.Rest, RoomType.Horde, RoomType.Shop };
                AssertNeverReplaces(recipe, mids, nextMidIndex: 1);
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
                AssertNeverReplaces(recipe, rests, nextMidIndex: 3);

                var shops = new List<RoomType>
                {
                    RoomType.Shop,
                    RoomType.Shop,
                    RoomType.Shop,
                    RoomType.Horde,
                };
                AssertNeverReplaces(recipe, shops, nextMidIndex: 3);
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
                var chain = new EncounterChain(definition);
                var bossIndex = chain.FindFirstIndex(RoomType.Boss);

                var replaced = false;
                for (var seed = 0; seed < 40 && !replaced; seed++)
                {
                    if (!NextRoomReliefPlanner.TryPlanFromChain(
                            chain,
                            currentChainIndex: 4,
                            healthFraction: 0.25f,
                            HardStretchReliefSettings.Default,
                            recipe,
                            runSeed: seed,
                            out var chainIndex,
                            out var roomType,
                            out var sceneName))
                    {
                        continue;
                    }

                    Assert.That(chainIndex, Is.EqualTo(6));
                    Assert.That(roomType, Is.EqualTo(RoomType.Rest).Or.EqualTo(RoomType.Shop));
                    Assert.That(definition.TrySetEntry(chainIndex, new EncounterChainEntry(sceneName, roomType)), Is.True);
                    replaced = true;
                }

                Assert.That(replaced, Is.True, "expected relief to retarget the next Horde");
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
            var unset = default(HardStretchReliefSettings).ResolveUnset();
            Assert.That(unset.CombatRoomsInAStretch, Is.EqualTo(2));
            Assert.That(unset.MissingHealthBoost, Is.EqualTo(6f));

            var boostOff = new HardStretchReliefSettings
            {
                combatRoomsInAStretch = 2,
                missingHealthBoost = 0f,
            }.ResolveUnset();
            Assert.That(boostOff.MissingHealthBoost, Is.EqualTo(0f));
        }

        private static void AssertKeeps(RunRoomSequenceRecipe recipe, HardStretchReliefSettings settings, RoomType scheduled)
        {
            var mids = new List<RoomType> { RoomType.Horde, RoomType.Horde, scheduled };
            for (var seed = 0; seed < 15; seed++)
            {
                Assert.That(
                    NextRoomReliefPlanner.TryPlan(
                        mids,
                        nextMidIndex: 2,
                        consecutiveCombatRooms: 2,
                        healthFraction: 0f,
                        settings,
                        recipe,
                        new Random(seed),
                        out _,
                        out _),
                    Is.False,
                    $"rewrote a scheduled {scheduled} at seed {seed}");
            }
        }

        private static void AssertNeverReplaces(RunRoomSequenceRecipe recipe, List<RoomType> mids, int nextMidIndex)
        {
            for (var seed = 0; seed < 15; seed++)
            {
                Assert.That(
                    NextRoomReliefPlanner.TryPlan(
                        mids,
                        nextMidIndex,
                        consecutiveCombatRooms: 4,
                        healthFraction: 0f,
                        HardStretchReliefSettings.Default,
                        recipe,
                        new Random(seed),
                        out var picked,
                        out _),
                    Is.False,
                    $"replaced with {picked} at seed {seed}");
            }
        }

        private static List<RoomType> CombatRun()
        {
            return new List<RoomType>
            {
                RoomType.Horde,
                RoomType.Horde,
                RoomType.Horde,
                RoomType.Horde,
            };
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

            return EncounterChainBuilder.TrySampleMidType(copy, random, out picked);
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

using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs
{
    public sealed class EncounterChainBuilderTests
    {
        private sealed class ZeroRestDirector : IRoomSequenceWeightDirector
        {
            public void ModifyWeights(in RoomSequenceWeightContext context, float[] weightsByRoomType)
            {
                weightsByRoomType[(int)RoomType.Rest] = 0f;
            }
        }

        private sealed class OnlyRestDirector : IRoomSequenceWeightDirector
        {
            public void ModifyWeights(in RoomSequenceWeightContext context, float[] weightsByRoomType)
            {
                for (var i = 0; i < weightsByRoomType.Length; i++)
                {
                    weightsByRoomType[i] = 0f;
                }

                weightsByRoomType[(int)RoomType.Rest] = 100f;
            }
        }

        private RunRoomSequenceRecipe CreateRecipe(
            int midCount = 30,
            int? seed = 7,
            params RunRoomTypePool[] pools)
        {
            var recipe = ScriptableObject.CreateInstance<RunRoomSequenceRecipe>();
            recipe.SetMidRoomCount(midCount);
            recipe.SetBookendScenes("Hub", "Gate", "Boss");
            if (seed.HasValue)
            {
                recipe.SetSeed(seed.Value, true);
            }

            if (pools != null && pools.Length > 0)
            {
                recipe.SetMidRoomPools(pools);
            }

            return recipe;
        }

        private static List<RoomType> ExtractMidTypes(EncounterChainEntry[] entries)
        {
            var mids = new List<RoomType>();
            for (var i = 0; i < entries.Length; i++)
            {
                var type = entries[i].RoomType;
                if (type is RoomType.Home or RoomType.Gate or RoomType.Boss)
                {
                    continue;
                }

                mids.Add(type);
            }

            return mids;
        }

        [Test]
        public void Build_EmitsHomeThirtyMidsBossHome_WithGatesBetween()
        {
            var recipe = this.CreateRecipe();
            try
            {
                var entries = EncounterChainBuilder.Build(recipe, new Random(recipe.Seed));
                Assert.That(
                    entries.Length,
                    Is.EqualTo(EncounterChainGenerator.ExpectedEntryCount(recipe.MidRoomCount)));
                Assert.That(entries.Length, Is.EqualTo(65));
                Assert.That(entries[0].RoomType, Is.EqualTo(RoomType.Home));
                Assert.That(entries[0].SceneName, Is.EqualTo("Hub"));
                Assert.That(entries[^1].RoomType, Is.EqualTo(RoomType.Home));
                Assert.That(entries[^3].RoomType, Is.EqualTo(RoomType.Boss));

                for (var i = 0; i < entries.Length - 1; i++)
                {
                    var left = entries[i].RoomType;
                    var right = entries[i + 1].RoomType;
                    if (left != RoomType.Gate && right != RoomType.Gate)
                    {
                        Assert.Fail($"Adjacent non-gate pair at {i}: {left}/{right}");
                    }
                }

                Assert.That(ExtractMidTypes(entries), Has.Count.EqualTo(30));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void AreAdjacentForbidden_SeparatesDifferentReliefRooms()
        {
            Assert.That(
                EncounterChainBuilder.AreAdjacentForbidden(RoomType.Shop, RoomType.Rest),
                Is.True);
            Assert.That(
                EncounterChainBuilder.AreAdjacentForbidden(RoomType.Event, RoomType.Shop),
                Is.True);
            Assert.That(
                EncounterChainBuilder.AreAdjacentForbidden(RoomType.Rest, RoomType.Event),
                Is.True);
            Assert.That(
                EncounterChainBuilder.AreAdjacentForbidden(RoomType.Event, RoomType.Event),
                Is.False);
            Assert.That(
                EncounterChainBuilder.AreAdjacentForbidden(RoomType.Event, RoomType.Horde),
                Is.False);
            Assert.That(
                EncounterChainBuilder.AreAdjacentForbidden(RoomType.Elite, RoomType.Event),
                Is.False);
        }

        [Test]
        public void Build_EventPool_PlacesEventScenes()
        {
            var recipe = this.CreateRecipe(
                midCount: 6,
                seed: 1,
                new RunRoomTypePool(RoomType.Event, 100f, "Event"));
            try
            {
                var entries = EncounterChainBuilder.Build(recipe, new Random(1));
                var mids = ExtractMidTypes(entries);
                Assert.That(mids, Has.Count.EqualTo(6));
                Assert.That(mids, Has.Some.EqualTo(RoomType.Crossroads));
                Assert.That(
                    mids.FindAll(type => type != RoomType.Crossroads),
                    Is.All.EqualTo(RoomType.Event));
                Assert.That(
                    ExtractMidScenes(entries).FindAll(name => name != "Crossroads"),
                    Is.All.EqualTo("Event"));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void Build_ZeroWeightEvent_IsExcluded()
        {
            var recipe = this.CreateRecipe(
                midCount: 12,
                seed: 4,
                new RunRoomTypePool(RoomType.Horde, 100f, "Horde_01"),
                new RunRoomTypePool(RoomType.Event, 0f, "Event"));
            try
            {
                var mids = ExtractMidTypes(
                    EncounterChainBuilder.Build(recipe, new Random(4)));
                Assert.That(mids, Has.None.EqualTo(RoomType.Event));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void Build_NeverPlacesEventNextToShopOrRest()
        {
            var recipe = this.CreateRecipe(
                midCount: 30,
                seed: 11,
                new RunRoomTypePool(RoomType.Event, 40f, "Event"),
                new RunRoomTypePool(RoomType.Shop, 30f, "Shop"),
                new RunRoomTypePool(RoomType.Rest, 30f, "Rest"));
            try
            {
                for (var seed = 0; seed < 40; seed++)
                {
                    var mids = ExtractMidTypes(
                        EncounterChainBuilder.Build(recipe, new Random(seed)));
                    for (var i = 0; i < mids.Count - 1; i++)
                    {
                        Assert.That(
                            EncounterChainBuilder.AreAdjacentForbidden(mids[i], mids[i + 1]),
                            Is.False,
                            $"relief adjacency at mid {i} seed {seed}: {mids[i]}/{mids[i + 1]}");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void Build_NeverPlacesShopNextToRest()
        {
            var recipe = this.CreateRecipe(
                midCount: 30,
                seed: 11,
                new RunRoomTypePool(RoomType.Shop, 50f, "Shop"),
                new RunRoomTypePool(RoomType.Rest, 50f, "Rest"));
            try
            {
                for (var seed = 0; seed < 40; seed++)
                {
                    var mids = ExtractMidTypes(
                        EncounterChainBuilder.Build(recipe, new Random(seed)));
                    for (var i = 0; i < mids.Count - 1; i++)
                    {
                        Assert.That(
                            EncounterChainBuilder.AreAdjacentForbidden(mids[i], mids[i + 1]),
                            Is.False,
                            $"Shop/Rest adjacency at mid {i} seed {seed}");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void Build_EnforcesMaxStreak_WhenMultipleTypesWeighted()
        {
            var recipe = this.CreateRecipe(
                midCount: 30,
                seed: 3,
                new RunRoomTypePool(RoomType.Horde, 50f, "Horde_01"),
                new RunRoomTypePool(RoomType.Elite, 50f, "Elite"));
            try
            {
                for (var seed = 0; seed < 30; seed++)
                {
                    var mids = ExtractMidTypes(
                        EncounterChainBuilder.Build(recipe, new Random(seed)));
                    var streak = 1;
                    for (var i = 1; i < mids.Count; i++)
                    {
                        streak = mids[i] == mids[i - 1] ? streak + 1 : 1;
                        Assert.That(
                            streak,
                            Is.LessThanOrEqualTo(EncounterChainBuilder.MaxConsecutiveSameType),
                            $"streak at {i} seed {seed}");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void Build_SingleWeightedType_AllowsStreaks()
        {
            var recipe = this.CreateRecipe(
                midCount: 10,
                seed: 1,
                new RunRoomTypePool(RoomType.Horde, 100f, "Horde_01"));
            try
            {
                var mids = ExtractMidTypes(
                    EncounterChainBuilder.Build(recipe, new Random(1)));
                Assert.That(mids, Has.Count.EqualTo(10));
                Assert.That(mids, Has.Some.EqualTo(RoomType.Crossroads));
                Assert.That(
                    mids.FindAll(type => type != RoomType.Crossroads),
                    Is.All.EqualTo(RoomType.Horde));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void Build_SameSeed_IsDeterministic()
        {
            var recipe = this.CreateRecipe(seed: 42);
            try
            {
                var first = ExtractMidTypes(
                    EncounterChainBuilder.Build(recipe, new Random(42)));
                var second = ExtractMidTypes(
                    EncounterChainBuilder.Build(recipe, new Random(42)));
                Assert.That(second, Is.EqualTo(first));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void Build_DifferentSeeds_ProduceDifferentMidOrders()
        {
            var recipe = this.CreateRecipe(midCount: 30, seed: null);
            try
            {
                var first = ExtractMidTypes(
                    EncounterChainBuilder.Build(recipe, new Random(101)));
                var second = ExtractMidTypes(
                    EncounterChainBuilder.Build(recipe, new Random(202)));
                Assert.That(second, Is.Not.EqualTo(first));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void Build_ZeroWeightType_IsExcluded()
        {
            var recipe = this.CreateRecipe(
                midCount: 20,
                seed: 9,
                new RunRoomTypePool(RoomType.Horde, 100f, "Horde_01"),
                new RunRoomTypePool(RoomType.Shop, 0f, "Shop"));
            try
            {
                var mids = ExtractMidTypes(
                    EncounterChainBuilder.Build(recipe, new Random(9)));
                Assert.That(mids, Has.None.EqualTo(RoomType.Shop));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void Build_DirectorCanZeroRest()
        {
            var recipe = this.CreateRecipe(
                midCount: 24,
                seed: 5,
                new RunRoomTypePool(RoomType.Horde, 40f, "Horde_01"),
                new RunRoomTypePool(RoomType.Rest, 40f, "Rest"),
                new RunRoomTypePool(RoomType.Elite, 20f, "Elite"));
            try
            {
                var mids = ExtractMidTypes(
                    EncounterChainBuilder.Build(recipe, new Random(5), new ZeroRestDirector()));
                Assert.That(mids, Has.None.EqualTo(RoomType.Rest));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void Build_DirectorCanForceRest()
        {
            var recipe = this.CreateRecipe(
                midCount: 12,
                seed: 2,
                new RunRoomTypePool(RoomType.Horde, 100f, "Horde_01"),
                new RunRoomTypePool(RoomType.Rest, 1f, "Rest"));
            try
            {
                var mids = ExtractMidTypes(
                    EncounterChainBuilder.Build(recipe, new Random(2), new OnlyRestDirector()));
                Assert.That(
                    mids.FindAll(type => type != RoomType.Crossroads),
                    Is.All.EqualTo(RoomType.Rest));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void Build_NullDirector_MatchesBaseOnly()
        {
            var recipe = this.CreateRecipe(seed: 13);
            try
            {
                var withNull = ExtractMidTypes(
                    EncounterChainBuilder.Build(recipe, new Random(13), null));
                var without = ExtractMidTypes(
                    EncounterChainBuilder.Build(recipe, new Random(13)));
                Assert.That(withNull, Is.EqualTo(without));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void Build_TeachingHorde_OnlyAsFirstMidScene()
        {
            var recipe = this.CreateRecipe(
                midCount: 30,
                seed: 7,
                new RunRoomTypePool(
                    RoomType.Horde,
                    100f,
                    "TeachingHorde",
                    "Horde_01",
                    "Horde_02",
                    "Horde_03"));
            try
            {
                var sawTeachingAsFirst = false;
                for (var seed = 0; seed < 80; seed++)
                {
                    var entries = EncounterChainBuilder.Build(recipe, new Random(seed));
                    var midScenes = ExtractMidScenes(entries);
                    Assert.That(midScenes, Has.Count.EqualTo(30));

                    for (var i = 0; i < midScenes.Count; i++)
                    {
                        if (midScenes[i] != "TeachingHorde")
                        {
                            continue;
                        }

                        Assert.That(i, Is.EqualTo(0), $"TeachingHorde at mid {i} seed {seed}");
                        sawTeachingAsFirst = true;
                    }
                }

                Assert.That(sawTeachingAsFirst, Is.True, "expected TeachingHorde as first mid at least once");
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void FilterScenesForMidIndex_RemovesTeachingAfterFirst()
        {
            var scenes = new[] { "TeachingHorde", "Horde_01", "Horde_02" };
            Assert.That(
                EncounterChainBuilder.FilterScenesForMidIndex(scenes, 0),
                Is.EqualTo(scenes));
            Assert.That(
                EncounterChainBuilder.FilterScenesForMidIndex(scenes, 1),
                Is.EqualTo(new[] { "Horde_01", "Horde_02" }));
        }

        [Test]
        public void Build_InsertsCrossroadsWithPathStretchBetween_AndNoPreBossCrossroads()
        {
            var recipe = this.CreateRecipe(
                midCount: 30,
                seed: 7,
                new RunRoomTypePool(RoomType.Horde, 100f, "Horde_01"));
            recipe.SetPathStretch(3, 5);
            try
            {
                for (var seed = 0; seed < 40; seed++)
                {
                    var mids = ExtractMidTypes(
                        EncounterChainBuilder.Build(recipe, new Random(seed)));
                    Assert.That(mids[0], Is.Not.EqualTo(RoomType.Crossroads));
                    Assert.That(mids[1], Is.EqualTo(RoomType.Crossroads));

                    var crossroadIndices = new List<int>();
                    for (var i = 0; i < mids.Count; i++)
                    {
                        if (mids[i] == RoomType.Crossroads)
                        {
                            crossroadIndices.Add(i);
                        }
                    }

                    Assert.That(crossroadIndices, Is.Not.Empty);
                    for (var c = 0; c < crossroadIndices.Count - 1; c++)
                    {
                        var gap = crossroadIndices[c + 1] - crossroadIndices[c] - 1;
                        Assert.That(gap, Is.InRange(3, 5), $"stretch seed {seed} between {c}/{c + 1}");
                    }

                    var lastCrossroads = crossroadIndices[^1];
                    var roomsAfterLast = mids.Count - lastCrossroads - 1;
                    Assert.That(mids[^1], Is.Not.EqualTo(RoomType.Crossroads));
                    Assert.That(
                        roomsAfterLast,
                        Is.GreaterThanOrEqualTo(3),
                        $"last Crossroads should keep a stretch before boss (seed {seed})");
                    // After the last Crossroads: a stretch [min,max], then optionally a short
                    // pre-boss fill with remaining < 1+min (so at most min more rooms).
                    Assert.That(roomsAfterLast, Is.LessThanOrEqualTo(5 + 3), $"seed {seed}");
                }
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void Build_PlacesNormalPassageAfterCrossroads()
        {
            var recipe = this.CreateRecipe(
                midCount: 12,
                seed: 4,
                new RunRoomTypePool(RoomType.Horde, 100f, "Horde_01"));
            recipe.SetBookendScenes("Hub", "Gate", "Boss");
            recipe.SetPathStretch(3, 5);
            try
            {
                var entries = EncounterChainBuilder.Build(recipe, new Random(4));
                var sawCrossroads = false;
                for (var i = 0; i < entries.Length - 1; i++)
                {
                    if (entries[i].RoomType != RoomType.Crossroads)
                    {
                        continue;
                    }

                    sawCrossroads = true;
                    Assert.That(i + 1 < entries.Length - 1, Is.True);
                    Assert.That(entries[i + 1].RoomType, Is.EqualTo(RoomType.Gate));
                    Assert.That(entries[i + 1].SceneName, Is.EqualTo("Gate"));
                    Assert.That(entries[i + 2].RoomType, Is.Not.EqualTo(RoomType.Gate));
                }

                Assert.That(sawCrossroads, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void DefaultRecipe_UsesNormalPassageAfterCrossroads()
        {
            var recipe = AssetDatabase.LoadAssetAtPath<RunRoomSequenceRecipe>(
                "Assets/Runtime/Content/Runs/Resources/DefaultRunRoomSequenceRecipe.asset");
            Assert.That(recipe, Is.Not.Null);
            Assert.That(recipe.GateSceneName, Is.EqualTo("Gate"));
            Assert.That(recipe.PortalGateSceneName, Is.EqualTo("Gate"));
        }

        [Test]
        public void PickCrossroadsDestinations_ReturnsTwoDistinctSlateTypes()
        {
            var recipe = this.CreateRecipe(
                midCount: 8,
                seed: 1,
                new RunRoomTypePool(RoomType.Horde, 40f, "Horde_01"),
                new RunRoomTypePool(RoomType.Elite, 30f, "Elite"),
                new RunRoomTypePool(RoomType.Shop, 30f, "Shop"));
            try
            {
                for (var seed = 0; seed < 30; seed++)
                {
                    EncounterChainBuilder.PickCrossroadsDestinations(
                        recipe,
                        new Random(seed),
                        out var first,
                        out var second,
                        out var firstScene,
                        out var secondScene);
                    Assert.That(first, Is.Not.EqualTo(second));
                    Assert.That(
                        EncounterChainBuilder.CrossroadsDestinationTypes,
                        Does.Contain(first));
                    Assert.That(
                        EncounterChainBuilder.CrossroadsDestinationTypes,
                        Does.Contain(second));
                    Assert.That(firstScene, Is.Not.Null.And.Not.Empty);
                    Assert.That(secondScene, Is.Not.Null.And.Not.Empty);
                }
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void BuildEndlessSegment_HasTwentyEncounterRooms_AndAnExitGateAfterTheBoss()
        {
            var recipe = this.CreateRecipe(
                midCount: 30,
                seed: 4,
                new RunRoomTypePool(RoomType.Horde, 10f, "Horde_01"),
                new RunRoomTypePool(RoomType.Elite, 5f, "Elite_01"),
                new RunRoomTypePool(RoomType.Shop, 5f, "Shop"),
                new RunRoomTypePool(RoomType.Rest, 5f, "Rest"),
                new RunRoomTypePool(RoomType.Horde, 10f, "TeachingHorde", "Horde_01"));
            try
            {
                var entries = EncounterChainBuilder.BuildEndlessSegment(recipe, new Random(4), 20);

                Assert.That(entries.Length, Is.EqualTo(EncounterChainBuilder.EndlessSegmentEntryCount(20)));
                Assert.That(entries[^1].RoomType, Is.EqualTo(RoomType.Gate));
                Assert.That(entries[^2].RoomType, Is.EqualTo(RoomType.Boss));
                Assert.That(entries, Has.None.Matches<EncounterChainEntry>(entry => entry.RoomType == RoomType.Home));
                Assert.That(entries, Has.None.Matches<EncounterChainEntry>(entry => entry.RoomType == RoomType.Crossroads));

                var encounters = 0;
                for (var i = 0; i < entries.Length; i++)
                {
                    if (entries[i].RoomType == RoomType.Gate)
                    {
                        continue;
                    }

                    encounters++;
                    if (i + 1 < entries.Length)
                    {
                        Assert.That(entries[i + 1].RoomType, Is.EqualTo(RoomType.Gate));
                    }

                    Assert.That(entries[i].SceneName, Is.Not.EqualTo("TeachingHorde"));
                }

                Assert.That(encounters, Is.EqualTo(21));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void AppendEndlessSegment_KeepsPrefix_AndDropsTrailingHub()
        {
            var recipe = this.CreateRecipe(
                midCount: 4,
                seed: 11,
                new RunRoomTypePool(RoomType.Horde, 1f, "Horde_01"));
            try
            {
                var generator = new EncounterChainGenerator { Recipe = recipe };
                var definition = generator.Regenerate();
                var bossIndex = -1;
                for (var i = 0; i < definition.Count; i++)
                {
                    if (definition.GetEntry(i).RoomType == RoomType.Boss)
                    {
                        bossIndex = i;
                    }
                }

                Assert.That(bossIndex, Is.GreaterThan(0));
                Assert.That(definition.GetEntry(definition.Count - 1).RoomType, Is.EqualTo(RoomType.Home));

                var prefix = new EncounterChainEntry[bossIndex + 1];
                for (var i = 0; i <= bossIndex; i++)
                {
                    prefix[i] = definition.GetEntry(i);
                }

                Assert.That(generator.AppendEndlessSegment(bossIndex), Is.True);

                var segmentLength = EncounterChainBuilder.EndlessSegmentEntryCount(recipe.EndlessRoomsBetweenBosses);
                Assert.That(definition.Count, Is.EqualTo(prefix.Length + segmentLength));
                for (var i = 0; i < prefix.Length; i++)
                {
                    Assert.That(definition.GetEntry(i).SceneName, Is.EqualTo(prefix[i].SceneName));
                    Assert.That(definition.GetEntry(i).RoomType, Is.EqualTo(prefix[i].RoomType));
                }

                Assert.That(definition.GetEntry(definition.Count - 1).RoomType, Is.EqualTo(RoomType.Gate));
                Assert.That(definition.GetEntry(definition.Count - 2).RoomType, Is.EqualTo(RoomType.Boss));
                Assert.That(
                    definition.GetEntry(bossIndex + 1).RoomType,
                    Is.EqualTo(RoomType.Gate));

                var addedEncounters = 0;
                for (var i = bossIndex + 1; i < definition.Count; i++)
                {
                    var type = definition.GetEntry(i).RoomType;
                    if (type is not RoomType.Gate and not RoomType.Boss)
                    {
                        addedEncounters++;
                    }
                }

                Assert.That(addedEncounters, Is.EqualTo(20));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void AppendEndlessSegment_KeepsExistingExitGate_AndContinuesWithARoom()
        {
            var recipe = this.CreateRecipe(
                midCount: 4,
                seed: 11,
                new RunRoomTypePool(RoomType.Horde, 1f, "Horde_01"));
            try
            {
                var generator = new EncounterChainGenerator { Recipe = recipe };
                var definition = generator.Regenerate();
                var bossIndex = -1;
                for (var i = 0; i < definition.Count; i++)
                {
                    if (definition.GetEntry(i).RoomType == RoomType.Boss)
                    {
                        bossIndex = i;
                    }
                }

                var gateIndex = bossIndex + 1;
                Assert.That(definition.GetEntry(gateIndex).RoomType, Is.EqualTo(RoomType.Gate));
                var keptGate = definition.GetEntry(gateIndex);

                Assert.That(generator.AppendEndlessSegment(gateIndex), Is.True);

                Assert.That(definition.GetEntry(gateIndex).SceneName, Is.EqualTo(keptGate.SceneName));
                Assert.That(definition.GetEntry(gateIndex).RoomType, Is.EqualTo(RoomType.Gate));
                Assert.That(definition.GetEntry(gateIndex + 1).RoomType, Is.Not.EqualTo(RoomType.Gate));
                Assert.That(definition.GetEntry(gateIndex + 2).RoomType, Is.EqualTo(RoomType.Gate));
                Assert.That(definition.GetEntry(definition.Count - 1).RoomType, Is.EqualTo(RoomType.Gate));
                Assert.That(definition.GetEntry(definition.Count - 2).RoomType, Is.EqualTo(RoomType.Boss));
                Assert.That(
                    definition.Count,
                    Is.EqualTo(gateIndex + 1 + EncounterChainBuilder.EndlessContinuationEntryCount(recipe.EndlessRoomsBetweenBosses)));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        private static List<string> ExtractMidScenes(EncounterChainEntry[] entries)
        {
            var mids = new List<string>();
            for (var i = 0; i < entries.Length; i++)
            {
                var type = entries[i].RoomType;
                if (type is RoomType.Home or RoomType.Gate or RoomType.Boss)
                {
                    continue;
                }

                mids.Add(entries[i].SceneName);
            }

            return mids;
        }
    }
}

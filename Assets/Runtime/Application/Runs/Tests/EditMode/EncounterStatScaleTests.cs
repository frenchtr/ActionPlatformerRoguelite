using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs
{
    public sealed class EncounterStatScaleTests
    {
        [Test]
        public void Depth_IsOneAtTheFirstCombatRoom_AndTopOfTheCurveAtTheBoss()
        {
            var threat = EncounterThreat.Default;

            var first = threat.MultipliersFor(Facts(RoomType.Horde, combatOrdinal: 0, expected: 10));
            Assert.That(first.Health, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(first.Damage, Is.EqualTo(1f).Within(0.0001f));

            var middle = threat.MultipliersFor(Facts(RoomType.Horde, combatOrdinal: 5, expected: 10));
            Assert.That(middle.Health, Is.EqualTo(1.2f).Within(0.0001f));
            Assert.That(middle.Damage, Is.EqualTo(1.35f).Within(0.0001f));

            var elite = threat.MultipliersFor(Facts(RoomType.Elite, combatOrdinal: 5, expected: 10));
            Assert.That(elite.Health, Is.EqualTo(1.2f).Within(0.0001f));
            Assert.That(elite.Damage, Is.EqualTo(1.35f).Within(0.0001f));

            var boss = threat.MultipliersFor(Facts(RoomType.Boss, combatOrdinal: 0, expected: 10));
            Assert.That(boss.Health, Is.EqualTo(1.4f).Within(0.0001f));
            Assert.That(boss.Damage, Is.EqualTo(1.7f).Within(0.0001f));

            var shop = threat.MultipliersFor(Facts(RoomType.Shop, combatOrdinal: 0, expected: 10));
            Assert.That(shop.Health, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(shop.Damage, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void DefaultRecipe_ScalesHealthFasterThanDamage()
        {
            var recipe = AssetDatabase.LoadAssetAtPath<RunRoomSequenceRecipe>(
                "Assets/Runtime/Content/Runs/Resources/DefaultRunRoomSequenceRecipe.asset");
            Assert.That(recipe, Is.Not.Null);
            Assert.That(recipe.EnemyStatScalePerRoom, Is.EqualTo(0.04f).Within(0.0001f));
            Assert.That(recipe.EnemyDamageScalePerRoom, Is.EqualTo(0.015f).Within(0.0001f));
            Assert.That(recipe.XpPerCombatRoom, Is.EqualTo(120f).Within(0.0001f));
            Assert.That(recipe.ScalePerSurplusLevel, Is.EqualTo(0.08f).Within(0.0001f));
            Assert.That(EventSceneNames(recipe), Is.EqualTo(new[] { "Event" }));
            Assert.That(EventWeight(recipe), Is.EqualTo(18f).Within(0.0001f));
            Assert.That(HordeSceneNames(recipe), Is.EqualTo(new[] { "TeachingHorde", "Combat_06" }));
            Assert.That(EncounterThreat.MaxHealthMultiplier, Is.EqualTo(1.4f).Within(0.0001f));
            Assert.That(EncounterThreat.MaxDamageMultiplier, Is.EqualTo(1.7f).Within(0.0001f));

            var endless = Facts(
                RoomType.Horde,
                combatOrdinal: 0,
                expected: 31,
                endless: true,
                roomsReached: 31,
                recipe: new EncounterThreatRecipe(
                    recipe.EnemyStatScalePerRoom,
                    recipe.EnemyDamageScalePerRoom,
                    recipe.XpPerCombatRoom,
                    recipe.ScalePerSurplusLevel));
            var multipliers = EncounterThreat.Default.MultipliersFor(endless);
            Assert.That(multipliers.Damage, Is.LessThan(multipliers.Health));
        }

        [Test]
        public void Endless_StaysAtOneUntilEndlessIsActive()
        {
            var inactive = EncounterThreat.Default.MultipliersFor(Facts(
                RoomType.Horde,
                combatOrdinal: 0,
                expected: 31,
                endless: false,
                roomsReached: 31));
            Assert.That(inactive.Health, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(inactive.Damage, Is.EqualTo(1f).Within(0.0001f));

            var active = EncounterThreat.Default.MultipliersFor(Facts(
                RoomType.Horde,
                combatOrdinal: 0,
                expected: 31,
                endless: true,
                roomsReached: 31));
            Assert.That(active.Health, Is.EqualTo(1f + (0.04f * 31f)).Within(0.0001f));
            Assert.That(active.Damage, Is.EqualTo(1f + (0.015f * 31f)).Within(0.0001f));
        }

        [Test]
        public void Multipliers_ComposeDepthEndlessAndPlayerLevel()
        {
            var facts = new EncounterThreatFacts
            {
                RoomType = RoomType.Horde,
                CombatOrdinal = 5,
                ExpectedCombatRooms = 10,
                EndlessActive = true,
                EncounterRoomsReached = 5,
                CombatRoomsBefore = 3,
                HasPlayerLevel = true,
                PlayerLevel = 6,
                BaseRequiredXp = 100f,
                Recipe = EncounterThreatRecipe.Default,
            };

            // Depth at 5/10: health 1.2, damage 1.35. Endless over 5 rooms: health 1.2, damage 1.075.
            // Level 6 against the level 3 pace of 3 cleared combat rooms: surplus 1.24.
            var surplus = PlayerLevelEnemyScale.ForSpawn(6, 3, 120f, 100f, 0.08f);
            Assert.That(surplus, Is.EqualTo(1.24f).Within(0.0001f));

            var horde = EncounterThreat.Default.MultipliersFor(facts);
            Assert.That(horde.Health, Is.EqualTo(1.2f * 1.2f * 1.24f).Within(0.0001f));
            Assert.That(horde.Damage, Is.EqualTo(1.35f * 1.075f * 1.24f).Within(0.0001f));

            var elite = EncounterThreat.Default.MultipliersFor(new EncounterThreatFacts
            {
                RoomType = RoomType.Elite,
                CombatOrdinal = 5,
                ExpectedCombatRooms = 10,
                EndlessActive = true,
                EncounterRoomsReached = 5,
                CombatRoomsBefore = 3,
                HasPlayerLevel = true,
                PlayerLevel = 6,
                BaseRequiredXp = 100f,
                Recipe = EncounterThreatRecipe.Default,
            });
            Assert.That(elite.Health, Is.EqualTo(horde.Health).Within(0.0001f));
            Assert.That(elite.Damage, Is.EqualTo(horde.Damage).Within(0.0001f));

            var boss = EncounterThreat.Default.MultipliersFor(new EncounterThreatFacts
            {
                RoomType = RoomType.Boss,
                CombatOrdinal = 0,
                ExpectedCombatRooms = 10,
                EndlessActive = true,
                EncounterRoomsReached = 5,
                CombatRoomsBefore = 3,
                HasPlayerLevel = true,
                PlayerLevel = 6,
                BaseRequiredXp = 100f,
                Recipe = EncounterThreatRecipe.Default,
            });
            Assert.That(boss.Health, Is.EqualTo(1.4f * 1.2f * 1.24f).Within(0.0001f));
            Assert.That(boss.Damage, Is.EqualTo(1.7f * 1.075f * 1.24f).Within(0.0001f));
        }

        [Test]
        public void ExpectedCombatRooms_UsesRecipeWeights_OrFallsBackToTheChain()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            try
            {
                definition.SetEntries(new[]
                {
                    new EncounterChainEntry("Hub", RoomType.Home),
                    new EncounterChainEntry("Gate", RoomType.Gate),
                    new EncounterChainEntry("Horde", RoomType.Horde),
                    new EncounterChainEntry("Gate", RoomType.Gate),
                    new EncounterChainEntry("Elite", RoomType.Elite),
                    new EncounterChainEntry("Gate", RoomType.Gate),
                    new EncounterChainEntry("Shop", RoomType.Shop),
                });
                var chain = new RunSequence(definition);

                var weighted = new EncounterThreatRecipe(0.04f, 0.015f, 120f, 0.08f, 30, 52f, 10f, 118f);
                Assert.That(EncounterThreat.ExpectedCombatRooms(weighted, chain), Is.EqualTo(16));
                Assert.That(EncounterThreat.ExpectedCombatRooms(EncounterThreatRecipe.Default, chain), Is.EqualTo(2));
                Assert.That(EncounterThreat.ExpectedCombatRooms(EncounterThreatRecipe.Default, null), Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void EncounterRoomsReached_CountsNonGateNonHome_ThroughTheCursor()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            try
            {
                var entries = new EncounterChainEntry[3 + (30 * 2) + 2];
                var index = 0;
                entries[index++] = new EncounterChainEntry("Hub", RoomType.Home);
                for (var room = 0; room < 30; room++)
                {
                    entries[index++] = new EncounterChainEntry("Gate", RoomType.Gate);
                    entries[index++] = new EncounterChainEntry("Horde", RoomType.Horde);
                }

                entries[index++] = new EncounterChainEntry("Gate", RoomType.Gate);
                entries[index++] = new EncounterChainEntry("Boss", RoomType.Boss);
                definition.SetEntries(entries);

                var chain = new RunSequence(definition);
                var bossIndex = chain.FindLastIndex(RoomType.Boss);

                Assert.That(EncounterProgress.CountEncounterRoomsReached(chain, -1), Is.EqualTo(0));
                Assert.That(EncounterProgress.CountEncounterRoomsReached(chain, 0), Is.EqualTo(0));
                Assert.That(EncounterProgress.CountEncounterRoomsReached(chain, bossIndex), Is.EqualTo(31));
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }

        private static EncounterThreatFacts Facts(
            RoomType type,
            int combatOrdinal,
            int expected,
            bool endless = false,
            int roomsReached = 0,
            EncounterThreatRecipe? recipe = null)
        {
            return new EncounterThreatFacts
            {
                RoomType = type,
                CombatOrdinal = combatOrdinal,
                ExpectedCombatRooms = expected,
                EndlessActive = endless,
                EncounterRoomsReached = roomsReached,
                CombatRoomsBefore = 0,
                HasPlayerLevel = false,
                PlayerLevel = 1,
                BaseRequiredXp = PlayerLevelEnemyScale.DefaultBaseRequired,
                Recipe = recipe ?? EncounterThreatRecipe.Default,
            };
        }

        private static string[] EventSceneNames(RunRoomSequenceRecipe recipe)
        {
            var pools = recipe.MidRoomPools;
            for (var i = 0; i < pools.Length; i++)
            {
                if (pools[i].RoomType == RoomType.Event)
                {
                    return pools[i].SceneNames;
                }
            }

            return System.Array.Empty<string>();
        }

        private static string[] HordeSceneNames(RunRoomSequenceRecipe recipe)
        {
            var pools = recipe.MidRoomPools;
            for (var i = 0; i < pools.Length; i++)
            {
                if (pools[i].RoomType == RoomType.Horde)
                {
                    return pools[i].SceneNames;
                }
            }

            return System.Array.Empty<string>();
        }

        private static float EventWeight(RunRoomSequenceRecipe recipe)
        {
            var pools = recipe.MidRoomPools;
            for (var i = 0; i < pools.Length; i++)
            {
                if (pools[i].RoomType == RoomType.Event)
                {
                    return pools[i].Weight;
                }
            }

            return 0f;
        }
    }
}

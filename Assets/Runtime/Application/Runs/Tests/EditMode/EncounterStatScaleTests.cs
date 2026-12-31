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
        public void Multiplier_IsOneAtZeroRooms_AndScalesWithEncounterRooms()
        {
            const float scale = 0.04f;

            Assert.That(EncounterStatScale.Multiplier(0, scale), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(EncounterStatScale.Multiplier(31, scale), Is.EqualTo(1f + (scale * 31f)).Within(0.0001f));
            Assert.That(EncounterStatScale.Multiplier(52, scale), Is.EqualTo(1f + (scale * 52f)).Within(0.0001f));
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
            Assert.That(
                EncounterStatScale.ForSpawn(true, 31, recipe.EnemyDamageScalePerRoom),
                Is.LessThan(EncounterStatScale.ForSpawn(true, 31, recipe.EnemyStatScalePerRoom)));
            Assert.That(RunThreatCurve.MaxHealthMultiplier, Is.EqualTo(1.4f).Within(0.0001f));
            Assert.That(RunThreatCurve.MaxDamageMultiplier, Is.EqualTo(1.7f).Within(0.0001f));
        }

        [Test]
        public void ForSpawn_StaysAtOne_UntilEndlessIsActive()
        {
            Assert.That(EncounterStatScale.ForSpawn(false, 31, 0.04f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(
                EncounterStatScale.ForSpawn(true, 31, 0.04f),
                Is.EqualTo(1f + (0.04f * 31f)).Within(0.0001f));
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

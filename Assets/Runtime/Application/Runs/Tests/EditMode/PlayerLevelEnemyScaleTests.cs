using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using ExperienceModel = TravisRFrench.ActionPlatformerRoguelite.Domain.Experience.Experience;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs
{
    public sealed class PlayerLevelEnemyScaleTests
    {
        [Test]
        public void ExpectedLevel_IsOne_WhenNoCombatRoomHasBeenCleared()
        {
            Assert.That(PlayerLevelEnemyScale.ExpectedLevel(0, 120f, 100f), Is.EqualTo(1));
            Assert.That(
                PlayerLevelEnemyScale.ForSpawn(1, 0, 120f, 100f, 0.08f),
                Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void Multiplier_IsOne_WhenThePlayerIsAtOrBelowTheExpectedLevel()
        {
            Assert.That(PlayerLevelEnemyScale.Multiplier(2, 4, 0.08f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(PlayerLevelEnemyScale.Multiplier(4, 4, 0.08f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(PlayerLevelEnemyScale.Multiplier(4, 4, 0f), Is.EqualTo(1f).Within(0.0001f));

            // 360 XP is level 3 (100 + 200, with 60 toward level 4).
            Assert.That(PlayerLevelEnemyScale.ExpectedLevel(3, 120f, 100f), Is.EqualTo(3));
            Assert.That(
                PlayerLevelEnemyScale.ForSpawn(2, 3, 120f, 100f, 0.08f),
                Is.EqualTo(1f).Within(0.0001f));
            Assert.That(
                PlayerLevelEnemyScale.ForSpawn(3, 3, 120f, 100f, 0.08f),
                Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void Multiplier_AddsEightPercent_PerLevelAhead()
        {
            Assert.That(PlayerLevelEnemyScale.Multiplier(6, 4, 0.08f), Is.EqualTo(1.16f).Within(0.0001f));

            // The room in progress does not count, so a level-up there still raises the next wave.
            Assert.That(
                PlayerLevelEnemyScale.ForSpawn(3, 0, 120f, 100f, 0.08f),
                Is.EqualTo(1.16f).Within(0.0001f));
        }

        [Test]
        public void LevelAfterXp_MatchesExperienceGain()
        {
            var entity = new FakeEntity();
            using var experience = new ExperienceModel(entity, null, baseRequired: 100f);
            entity.Experience = experience;

            experience.Gain(null, 100f);
            Assert.That(experience.Level, Is.EqualTo(2));
            Assert.That(ExperienceModel.LevelAfterXp(100f, 100f), Is.EqualTo(experience.Level));

            experience.Gain(null, 200f);
            Assert.That(experience.Level, Is.EqualTo(3));
            Assert.That(ExperienceModel.LevelAfterXp(300f, 100f), Is.EqualTo(experience.Level));
        }

        [Test]
        public void Multipliers_AreTheProduct_AndOneTimesLeavesAuthoredHealth()
        {
            var onPace = EncounterThreat.Default.MultipliersFor(new EncounterThreatFacts
            {
                RoomType = RoomType.Horde,
                CombatOrdinal = 0,
                ExpectedCombatRooms = 31,
                EndlessActive = false,
                EncounterRoomsReached = 8,
                CombatRoomsBefore = 1,
                HasPlayerLevel = true,
                PlayerLevel = 2,
                BaseRequiredXp = 100f,
                Recipe = EncounterThreatRecipe.Default,
            });
            Assert.That(onPace.Health, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(onPace.Damage, Is.EqualTo(1f).Within(0.0001f));

            // Depth is 1 on the first room, so this isolates Endless Continue and player level.
            var scaled = EncounterThreat.Default.MultipliersFor(new EncounterThreatFacts
            {
                RoomType = RoomType.Horde,
                CombatOrdinal = 0,
                ExpectedCombatRooms = 31,
                EndlessActive = true,
                EncounterRoomsReached = 5,
                CombatRoomsBefore = 3,
                HasPlayerLevel = true,
                PlayerLevel = 6,
                BaseRequiredXp = 100f,
                Recipe = EncounterThreatRecipe.Default,
            });
            Assert.That(scaled.Health, Is.EqualTo(1.2f * 1.24f).Within(0.0001f));
            Assert.That(scaled.Damage, Is.EqualTo((1f + (0.015f * 5f)) * 1.24f).Within(0.0001f));
            Assert.That(scaled.Damage, Is.LessThan(scaled.Health));

            AssertHealthUntouched(100f, 1f);
            AssertHealthUntouched(2700f, 1f);
            AssertHealthScaled(100f, 1.16f);
        }

        [Test]
        public void CombatRoomsBefore_SkipsTheCurrentRoom_AndRoomsThatPayNoXp()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            try
            {
                definition.SetEntries(
                    new[]
                    {
                        new EncounterChainEntry("Hub", RoomType.Home),
                        new EncounterChainEntry("Teaching", RoomType.Horde),
                        new EncounterChainEntry("Shop", RoomType.Shop),
                        new EncounterChainEntry("Elite", RoomType.Elite),
                        new EncounterChainEntry("Boss", RoomType.Boss),
                    });
                var chain = new RunSequence(definition);

                Assert.That(EncounterProgress.CountCombatRoomsBefore(null, 2), Is.EqualTo(0));
                Assert.That(EncounterProgress.CountCombatRoomsBefore(chain, 0), Is.EqualTo(0));
                Assert.That(EncounterProgress.CountCombatRoomsBefore(chain, 1), Is.EqualTo(0));
                Assert.That(EncounterProgress.CountCombatRoomsBefore(chain, 2), Is.EqualTo(1));
                Assert.That(EncounterProgress.CountCombatRoomsBefore(chain, 3), Is.EqualTo(1));
                Assert.That(EncounterProgress.CountCombatRoomsBefore(chain, 4), Is.EqualTo(2));
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void Recipe_UnsetPace_UsesTheDefaults()
        {
            var recipe = ScriptableObject.CreateInstance<RunRoomSequenceRecipe>();
            try
            {
                SetPrivate(recipe, "xpPerCombatRoom", 0f);
                SetPrivate(recipe, "scalePerSurplusLevel", 0f);

                Assert.That(recipe.XpPerCombatRoom, Is.EqualTo(120f));
                Assert.That(recipe.ScalePerSurplusLevel, Is.EqualTo(0.08f));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        private static void AssertHealthUntouched(float authored, float multiplier)
        {
            var enemy = new GameObject("enemy");
            try
            {
                var health = ArmedHealth(enemy, authored);
                var adapter = enemy.AddComponent<EncounterThreatAdapter>();
                adapter.Apply(multiplier, multiplier);

                Assert.That(health.Health.Maximum.Value, Is.EqualTo(authored).Within(0.0001f));
                Assert.That(health.Health.Current.Value, Is.EqualTo(authored).Within(0.0001f));
                Assert.That(adapter.DamageMultiplier, Is.EqualTo(multiplier).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        private static void AssertHealthScaled(float authored, float multiplier)
        {
            var enemy = new GameObject("enemy");
            try
            {
                var health = ArmedHealth(enemy, authored);
                var adapter = enemy.AddComponent<EncounterThreatAdapter>();
                adapter.Apply(multiplier, multiplier);

                Assert.That(health.Health.Maximum.Value, Is.EqualTo(authored * multiplier).Within(0.0001f));
                Assert.That(health.Health.Current.Value, Is.EqualTo(authored * multiplier).Within(0.0001f));
                Assert.That(adapter.DamageMultiplier, Is.EqualTo(multiplier).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        private static HealthBehaviour ArmedHealth(GameObject enemy, float authored)
        {
            var health = enemy.AddComponent<HealthBehaviour>();
            SetPrivate(health, "baseMaximum", authored);
            Invoke(health, "Awake");
            return health;
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private static void Invoke(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }

        private sealed class FakeEntity : IHasExperience
        {
            public IExperience Experience { get; set; }
        }
    }
}

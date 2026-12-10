using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;
using Random = System.Random;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Run
{
    public sealed class IntensityMeterTests
    {
        [TearDown]
        public void TearDown()
        {
            RunPacingDebug.Reset();
        }

        [Test]
        public void LowHealth_IsACurve_NotAThreshold()
        {
            var exponent = RoomPacingSettings.Default.LowHealthExponent;
            Assert.That(IntensityMeter.LowHealthCurve(1f, exponent), Is.EqualTo(0f));
            Assert.That(IntensityMeter.LowHealthCurve(0f, exponent), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(IntensityMeter.LowHealthCurve(0.99f, exponent), Is.GreaterThan(0f));

            var half = IntensityMeter.LowHealthCurve(0.5f, exponent);
            Assert.That(half, Is.GreaterThan(0f));
            Assert.That(half, Is.LessThan(0.5f));
            Assert.That(
                IntensityMeter.LowHealthCurve(0.2f, exponent),
                Is.GreaterThan(IntensityMeter.LowHealthCurve(0.8f, exponent)));

            var empty = Fight(health: 0f);
            var halfHealth = Fight(health: 0.5f);
            var full = Fight(health: 1f);
            Assert.That(empty.Intensity, Is.GreaterThan(halfHealth.Intensity));
            Assert.That(halfHealth.Intensity, Is.GreaterThan(full.Intensity));
        }

        [Test]
        public void AttackFrequency_AndPotentialDamage_RaiseIntensity()
        {
            var quiet = Fight();
            var attacking = Fight(attacks: 8);
            var heavier = Fight(attacks: 8, damage: 80f);
            Assert.That(attacking.Intensity, Is.GreaterThan(quiet.Intensity));
            Assert.That(heavier.Intensity, Is.GreaterThan(attacking.Intensity));
        }

        [Test]
        public void ElitesBosses_Surrounding_AndDuration_RaiseIntensity()
        {
            var alone = Fight();
            var elite = Fight(elite: true);
            var crowd = Fight(surrounding: 6);
            var surrounded = Fight(surrounding: 3, seconds: 6f);
            var nearby = Fight(surrounding: 2, seconds: 6f);
            Assert.That(elite.Intensity, Is.GreaterThan(alone.Intensity));
            Assert.That(crowd.Intensity, Is.GreaterThan(alone.Intensity));
            Assert.That(surrounded.Intensity, Is.GreaterThan(nearby.Intensity));
        }

        [Test]
        public void DodgesParriesAndBlocks_RaiseIntensity()
        {
            var idle = Fight();
            var defending = Fight(defenses: 4, defenseAmount: 20f);
            Assert.That(defending.Intensity, Is.GreaterThan(idle.Intensity));
        }

        [Test]
        public void SafeRooms_IgnoreThreat_AndDecayIsConfigurable()
        {
            foreach (var safe in new[]
                     {
                         RoomType.Rest,
                         RoomType.Shop,
                         RoomType.Event,
                         RoomType.Crossroads,
                         RoomType.Gate,
                         RoomType.Home,
                     })
            {
                var session = new RunPacingSession(RoomPacingSettings.Default);
                session.NoteEntered(safe);
                session.NoteAttack(200f);
                session.NoteDefense(40f);
                session.Tick(3f, surroundingEnemies: 6, eliteOrBossPresent: true, healthFraction: 0f);
                Assert.That(session.Intensity, Is.EqualTo(0f), safe.ToString());
            }

            var settings = RoomPacingSettings.Default;
            settings.intensityDecayPerSecond = 0.5f;
            settings.intensityRisePerSecond = 10f;
            var hot = new RunPacingSession(settings);
            hot.NoteEntered(RoomType.Boss);
            for (var i = 0; i < 30; i++)
            {
                hot.NoteAttack(200f);
                hot.NoteDefense(80f);
            }

            hot.Tick(1f, surroundingEnemies: 6, eliteOrBossPresent: true, healthFraction: 0f);
            Assert.That(hot.Intensity, Is.EqualTo(1f).Within(0.01f));

            hot.NoteEntered(RoomType.Rest);
            hot.NoteAttack(500f);
            hot.Tick(1f, surroundingEnemies: 6, eliteOrBossPresent: true, healthFraction: 0f);
            Assert.That(hot.Intensity, Is.EqualTo(0.5f).Within(0.01f));
        }

        [Test]
        public void HighIntensity_PresentsBreathersMoreOften_AndTightensCrossroads()
        {
            var recipe = ScriptableObject.CreateInstance<RunRoomSequenceRecipe>();
            try
            {
                recipe.SetMidRoomCount(30);
                recipe.SetPathStretch(3, 5);
                recipe.SetMidRoomPools(new[]
                {
                    new RunRoomTypePool(RoomType.Horde, 52f, "Combat_01"),
                    new RunRoomTypePool(RoomType.Elite, 10f, "Elite"),
                    new RunRoomTypePool(RoomType.Shop, 14f, "Shop"),
                    new RunRoomTypePool(RoomType.Rest, 24f, "Rest"),
                    new RunRoomTypePool(RoomType.Event, 12f, "Event"),
                });

                var mids = new List<RoomType> { RoomType.Horde, RoomType.Horde, RoomType.Horde };
                var coldOffers = 0;
                var hotOffers = 0;
                var coldCrossroads = 0;
                var hotCrossroads = 0;
                for (var seed = 0; seed < 200; seed++)
                {
                    if (Offer(recipe, mids, Portrait(0f), seed, out var coldType))
                    {
                        coldOffers++;
                        if (coldType == RoomType.Crossroads)
                        {
                            coldCrossroads++;
                        }
                    }

                    if (Offer(recipe, mids, Portrait(1f), seed, out var hotType))
                    {
                        hotOffers++;
                        if (hotType == RoomType.Crossroads)
                        {
                            hotCrossroads++;
                        }
                    }
                }

                Assert.That(hotOffers, Is.GreaterThan(coldOffers));
                Assert.That(hotCrossroads, Is.GreaterThan(coldCrossroads));

                var builtCold = 0;
                var builtHot = 0;
                var hotPortrait = Portrait(1f);
                for (var seed = 0; seed < 12; seed++)
                {
                    builtCold += CountCrossroads(EncounterChainBuilder.Build(recipe, new Random(seed)));
                    builtHot += CountCrossroads(
                        EncounterChainBuilder.Build(recipe, new Random(seed), null, hotPortrait));
                }

                Assert.That(builtHot, Is.GreaterThan(builtCold));
                Assert.That(EncounterChainBuilder.ChoosePathStretch(new Random(1), 3, 5, 1f), Is.EqualTo(3));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void LivingEnemiesNearThePlayer_AreTheSurroundCount()
        {
            var origin = new Vector3(10000f, 0f, 0f);
            var before = IntensityField.Measure(origin, 4f);
            var near = new GameObject("intensity-near");
            var far = new GameObject("intensity-far");
            try
            {
                near.transform.position = origin + new Vector3(2f, 0f, 0f);
                far.transform.position = origin + new Vector3(30f, 0f, 0f);
                near.AddComponent<EnemyDeath>();
                near.AddComponent<EliteMarker>();
                far.AddComponent<EnemyDeath>();

                var crowded = IntensityField.Measure(origin, 4f);
                Assert.That(crowded.SurroundingEnemies, Is.EqualTo(before.SurroundingEnemies + 1));
                Assert.That(crowded.EliteOrBossPresent, Is.True);
                Assert.That(IntensityField.IsWithin(origin, near.transform.position, 4f), Is.True);
                Assert.That(IntensityField.IsWithin(origin, far.transform.position, 4f), Is.False);

                var health = near.GetComponent<HealthBehaviour>();
                if (health.Health == null)
                {
                    typeof(HealthBehaviour)
                        .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                        .Invoke(health, null);
                }

                health.Health.TakeDamage(null, 1000f, null);
                var afterDeath = IntensityField.Measure(origin, 4f);
                Assert.That(afterDeath.SurroundingEnemies, Is.EqualTo(before.SurroundingEnemies));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(near);
                UnityEngine.Object.DestroyImmediate(far);
            }
        }

        private static RunPacingSession Fight(
            int attacks = 0,
            float damage = 0f,
            int defenses = 0,
            float defenseAmount = 0f,
            int surrounding = 0,
            bool elite = false,
            float health = 1f,
            float seconds = 1f)
        {
            var session = new RunPacingSession(RoomPacingSettings.Default);
            session.NoteEntered(RoomType.Horde);
            for (var i = 0; i < attacks; i++)
            {
                session.NoteAttack(damage);
            }

            for (var i = 0; i < defenses; i++)
            {
                session.NoteDefense(defenseAmount);
            }

            session.Tick(seconds, surrounding, elite, health);
            return session;
        }

        private static RoomPacingPortrait Portrait(float intensity)
        {
            return new RoomPacingPortrait(1f, 1f, 0, intensity, 0, false, default);
        }

        private static bool Offer(
            RunRoomSequenceRecipe recipe,
            List<RoomType> mids,
            RoomPacingPortrait portrait,
            int seed,
            out RoomType picked)
        {
            return NextRoomReliefPlanner.TryPlan(
                mids,
                nextMidIndex: 2,
                portrait,
                RoomPacingSettings.Default,
                recipe,
                new Random(seed),
                out picked,
                out _);
        }

        private static int CountCrossroads(EncounterChainEntry[] entries)
        {
            var count = 0;
            for (var i = 0; i < entries.Length; i++)
            {
                if (entries[i].RoomType == RoomType.Crossroads)
                {
                    count++;
                }
            }

            return count;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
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
    public sealed class IntensityMeterTests
    {
        [TearDown]
        public void TearDown()
        {
            RunPacingDebug.Reset();
        }

        [Test]
        public void AttackFrequency_RaisesIntensity_AndZeroDamageDoesNotRaiseTension()
        {
            var quiet = Fight();
            var attacking = Fight(attacks: 8);
            Assert.That(attacking.Intensity, Is.GreaterThan(quiet.Intensity));
            Assert.That(attacking.Tension, Is.EqualTo(0f));
            Assert.That(attacking.Fatigue, Is.EqualTo(0f));
        }

        [Test]
        public void Telegraphs_RaiseIntensityAndFatigue_NotTension()
        {
            var quiet = Fight();
            var telling = Fight(telegraphs: 4);
            Assert.That(telling.Intensity, Is.GreaterThan(quiet.Intensity));
            Assert.That(telling.Fatigue, Is.GreaterThan(quiet.Fatigue));
            Assert.That(telling.Tension, Is.EqualTo(0f));
        }

        [Test]
        public void CrowdAndTimeSurrounded_RaiseIntensity_AndTimeAlsoRaisesFatigue()
        {
            var alone = Fight();
            var crowd = Fight(surrounding: 6);
            var surrounded = Fight(surrounding: 3, seconds: 6f);
            var nearby = Fight(surrounding: 2, seconds: 6f);
            Assert.That(crowd.Intensity, Is.GreaterThan(alone.Intensity));
            Assert.That(surrounded.Intensity, Is.GreaterThan(nearby.Intensity));
            Assert.That(surrounded.Fatigue, Is.GreaterThan(nearby.Fatigue));
            Assert.That(nearby.Fatigue, Is.EqualTo(0f));
        }

        [Test]
        public void Defenses_RaiseIntensityAndFatigue_NotTension()
        {
            var idle = Fight();
            var defending = Fight(defenses: 4);
            Assert.That(defending.Intensity, Is.GreaterThan(idle.Intensity));
            Assert.That(defending.Fatigue, Is.GreaterThan(idle.Fatigue));
            Assert.That(defending.Tension, Is.EqualTo(0f));
        }

        [Test]
        public void PotentialDamage_RaisesTension_AndNotFatigue()
        {
            var harmless = Fight(attacks: 1);
            var heavy = Fight(attacks: 1, damage: 80f);
            Assert.That(harmless.Tension, Is.EqualTo(0f));
            Assert.That(heavy.Tension, Is.GreaterThan(harmless.Tension));
            Assert.That(heavy.Intensity, Is.EqualTo(harmless.Intensity).Within(0.001f));
            Assert.That(heavy.Fatigue, Is.EqualTo(0f));
        }

        [Test]
        public void LivingEliteOrBoss_RaisesTension_AndNotIntensity()
        {
            var pack = Fight();
            var elite = Fight(elite: true);
            Assert.That(elite.Tension, Is.GreaterThan(pack.Tension));
            Assert.That(elite.Intensity, Is.EqualTo(0f));
            Assert.That(elite.Fatigue, Is.EqualTo(0f));
        }

        [Test]
        public void LowHealth_RaisesTensionOnACurve_AndFullHealthDoesNot()
        {
            var full = Fight(health: 1f);
            var empty = Fight(health: 0f);
            var scratched = Fight(health: 0.95f);
            Assert.That(full.Tension, Is.EqualTo(0f));
            Assert.That(empty.Tension, Is.GreaterThan(scratched.Tension));
            Assert.That(empty.Intensity, Is.EqualTo(0f));
            Assert.That(PacingMeters.LowHealthCurve(1f, 1.6f), Is.EqualTo(0f));
            Assert.That(PacingMeters.LowHealthCurve(0f, 1.6f), Is.EqualTo(1f));
            Assert.That(PacingMeters.LowHealthCurve(0.95f, 1.6f), Is.LessThan(0.02f));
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
                session.NoteAttack(40f);
                session.NoteTelegraph();
                session.NoteDefense();
                session.Tick(
                    3f,
                    new PacingObservation { SurroundingEnemies = 6, EliteOrBossPresent = true },
                    healthFraction: 0f);
                Assert.That(session.Intensity, Is.EqualTo(0f), safe.ToString());
                Assert.That(session.Tension, Is.EqualTo(0f), safe.ToString());
            }

            var choice = new RunPacingSession(RoomPacingSettings.Default);
            choice.NoteEntered(RoomType.Crossroads);
            choice.Tick(1f, default);
            Assert.That(choice.Fatigue, Is.GreaterThan(0f));
            Assert.That(choice.Intensity, Is.EqualTo(0f));

            var settings = RoomPacingSettings.Default;
            settings.intensityDecayPerSecond = 0.5f;
            settings.intensityRisePerSecond = 10f;
            var hot = new RunPacingSession(settings);
            hot.NoteEntered(RoomType.Boss);
            for (var i = 0; i < 30; i++)
            {
                hot.NoteAttack();
                hot.NoteDefense();
            }

            hot.Tick(1f, new PacingObservation { SurroundingEnemies = 6 });
            Assert.That(hot.Intensity, Is.EqualTo(1f).Within(0.01f));

            hot.NoteEntered(RoomType.Rest);
            hot.NoteAttack();
            hot.Tick(1f, new PacingObservation { SurroundingEnemies = 6 });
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
                Assert.That(crowded.HasNearest, Is.True);
                Assert.That(crowded.NearestDistance, Is.EqualTo(2f).Within(0.001f));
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
            int telegraphs = 0,
            int defenses = 0,
            int surrounding = 0,
            float seconds = 1f,
            float health = 1f,
            bool elite = false)
        {
            var session = new RunPacingSession(RoomPacingSettings.Default);
            session.NoteEntered(RoomType.Horde);
            for (var i = 0; i < attacks; i++)
            {
                session.NoteAttack(damage);
            }

            for (var i = 0; i < telegraphs; i++)
            {
                session.NoteTelegraph();
            }

            for (var i = 0; i < defenses; i++)
            {
                session.NoteDefense();
            }

            session.Tick(
                seconds,
                new PacingObservation
                {
                    SurroundingEnemies = surrounding,
                    EliteOrBossPresent = elite,
                },
                health);
            return session;
        }

        private static RoomPacingPortrait Portrait(float intensity)
        {
            return new RoomPacingPortrait(1f, 1f, 0, intensity, 0f, 0f, 0, false, default);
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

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
        public void AttackFrequency_RaisesIntensity_AndEnemyDamageDoesNotRaiseTension()
        {
            var quiet = Fight();
            var attacking = Fight(attacks: 8);
            Assert.That(attacking.Intensity, Is.GreaterThan(quiet.Intensity));
            Assert.That(attacking.Tension, Is.EqualTo(0f));

            var far = new RunPacingSession(RoomPacingSettings.Default);
            far.NoteEntered(RoomType.Horde);
            far.NoteAttack();
            far.Tick(1f, Seen(distance: 30f, offsetX: 30f));
            Assert.That(far.Tension, Is.EqualTo(0f));
            Assert.That(far.Intensity, Is.GreaterThan(0f));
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
        public void Defenses_RaiseIntensityAndFatigue_AndOneDodgeDoesNotRaiseTension()
        {
            var idle = Fight();
            var defending = Fight(defenses: 4);
            Assert.That(defending.Intensity, Is.GreaterThan(idle.Intensity));
            Assert.That(defending.Fatigue, Is.GreaterThan(idle.Fatigue));
            Assert.That(defending.Tension, Is.EqualTo(0f));

            var oneDash = new RunPacingSession(RoomPacingSettings.Default);
            oneDash.NoteEntered(RoomType.Horde);
            oneDash.Tick(1f, Seen(dash: true));
            Assert.That(oneDash.Tension, Is.EqualTo(0f));
        }

        [Test]
        public void OpeningDistance_RaisesTension()
        {
            var session = new RunPacingSession(RoomPacingSettings.Default);
            session.NoteEntered(RoomType.Horde);
            session.Tick(0.2f, Seen(distance: 2f, offsetX: 2f));
            session.Tick(1f, Seen(distance: 6f, offsetX: 6f));
            Assert.That(session.Tension, Is.GreaterThan(0f));
            Assert.That(session.TensionBehavior, Is.EqualTo(TensionBehavior.Spacing));
        }

        [Test]
        public void Retreat_RaisesTension()
        {
            var backstep = new RunPacingSession(RoomPacingSettings.Default);
            backstep.NoteEntered(RoomType.Horde);
            backstep.Tick(1f, Seen(backstep: true));
            Assert.That(backstep.Tension, Is.GreaterThan(0f));
            Assert.That(backstep.TensionBehavior, Is.EqualTo(TensionBehavior.Retreat));

            var step = new RunPacingSession(RoomPacingSettings.Default);
            step.NoteEntered(RoomType.Horde);
            step.Tick(0.2f, Seen(moveX: -1f));
            Assert.That(step.Tension, Is.GreaterThan(0f));
            Assert.That(step.TensionBehavior, Is.EqualTo(TensionBehavior.Retreat));
        }

        [Test]
        public void DashRateAboveAttacks_RaisesTension()
        {
            var session = new RunPacingSession(RoomPacingSettings.Default);
            session.NoteEntered(RoomType.Horde);
            session.Tick(0.1f, Seen(dash: true));
            session.Tick(0.1f, Seen(dash: true));
            session.Tick(1f, Seen());
            Assert.That(session.Tension, Is.GreaterThan(0f));
            Assert.That(session.TensionBehavior, Is.EqualTo(TensionBehavior.Dodge));
        }

        [Test]
        public void BlockingWhileAttacksDrop_RaisesTension()
        {
            var blocking = new RunPacingSession(RoomPacingSettings.Default);
            blocking.NoteEntered(RoomType.Horde);
            blocking.Tick(1f, Seen(block: true));
            Assert.That(blocking.Tension, Is.GreaterThan(0f));
            Assert.That(blocking.TensionBehavior, Is.EqualTo(TensionBehavior.Block));

            var swinging = new RunPacingSession(RoomPacingSettings.Default);
            swinging.NoteEntered(RoomType.Horde);
            swinging.Tick(1f, Seen(block: true, attack: true));
            Assert.That(swinging.Tension, Is.EqualTo(0f));
        }

        [Test]
        public void AttackRateFallingNearAnEnemy_RaisesTension_AndASteadyRateDoesNot()
        {
            var hesitating = new RunPacingSession(RoomPacingSettings.Default);
            hesitating.NoteEntered(RoomType.Horde);
            for (var i = 0; i < 6; i++)
            {
                hesitating.Tick(0.05f, Seen(attack: true));
            }

            hesitating.Tick(3f, Seen());
            Assert.That(hesitating.Tension, Is.GreaterThan(0f));
            Assert.That(hesitating.TensionBehavior, Is.EqualTo(TensionBehavior.Hesitation));

            var steady = new RunPacingSession(RoomPacingSettings.Default);
            steady.NoteEntered(RoomType.Horde);
            for (var i = 0; i < 8; i++)
            {
                steady.Tick(0.05f, Seen(attack: true));
                steady.Tick(0.95f, Seen());
            }

            Assert.That(steady.Tension, Is.EqualTo(0f));
        }

        [Test]
        public void EarlyHeal_RaisesTensionMoreThanAHealAtTheBottom()
        {
            var early = new RunPacingSession(RoomPacingSettings.Default);
            early.NoteEntered(RoomType.Horde);
            early.NoteHeal(0.9f);
            early.Tick(1f, Seen());
            Assert.That(early.TensionBehavior, Is.EqualTo(TensionBehavior.Heal));

            var late = new RunPacingSession(RoomPacingSettings.Default);
            late.NoteEntered(RoomType.Horde);
            late.NoteHeal(0.05f);
            late.Tick(1f, Seen());
            Assert.That(early.Tension, Is.GreaterThan(late.Tension));

            var resting = new RunPacingSession(RoomPacingSettings.Default);
            resting.NoteEntered(RoomType.Rest);
            resting.NoteHeal(1f);
            resting.Tick(1f, Seen());
            Assert.That(resting.Tension, Is.EqualTo(0f));
        }

        [Test]
        public void SustainedFlight_RaisesTension()
        {
            var session = new RunPacingSession(RoomPacingSettings.Default);
            session.NoteEntered(RoomType.Horde);
            session.Tick(2f, Seen(moveX: -1f));
            Assert.That(session.Tension, Is.GreaterThan(0f));
            Assert.That(session.TensionBehavior, Is.EqualTo(TensionBehavior.Flight));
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
                session.NoteAttack();
                session.NoteTelegraph();
                session.NoteDefense();
                session.Tick(3f, Seen(surrounding: 6, moveX: -1f));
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
            int telegraphs = 0,
            int defenses = 0,
            int surrounding = 0,
            float seconds = 1f)
        {
            var session = new RunPacingSession(RoomPacingSettings.Default);
            session.NoteEntered(RoomType.Horde);
            for (var i = 0; i < attacks; i++)
            {
                session.NoteAttack();
            }

            for (var i = 0; i < telegraphs; i++)
            {
                session.NoteTelegraph();
            }

            for (var i = 0; i < defenses; i++)
            {
                session.NoteDefense();
            }

            session.Tick(seconds, new PacingObservation { SurroundingEnemies = surrounding });
            return session;
        }

        private static PacingObservation Seen(
            float distance = 2f,
            float offsetX = 2f,
            int surrounding = 1,
            float moveX = 0f,
            bool dash = false,
            bool backstep = false,
            bool attack = false,
            bool block = false)
        {
            return new PacingObservation
            {
                HasNearest = true,
                NearestDistance = distance,
                NearestOffsetX = offsetX,
                SurroundingEnemies = surrounding,
                MoveX = moveX,
                DashDown = dash,
                BackstepDown = backstep,
                AttackDown = attack,
                BlockHeld = block,
            };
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

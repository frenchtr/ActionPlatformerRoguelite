using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;
using UnityEngine.TestTools.Utils;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class AttackModuleHitboxTests
    {
        private static readonly Vector3EqualityComparer Comparer = new(0.0001f);

        [Test]
        public void ResolveHitVolume_StartsAtOriginAndKeepsAuthoredForwardEdge()
        {
            // Player prefab: size.x 2, forward offset 1.3. The authored near face sat
            // 0.3 ahead of the origin; the far face sat 2.3 ahead. The far face stays.
            var volume = AttackModule.ResolveHitVolume(
                new Vector3(2f, 3f, 4f),
                facingSign: 1f,
                heightOffset: 1f,
                hitboxSize: new Vector3(2f, 1.6f, 1.5f),
                forwardOffset: 1.3f);

            Assert.That(volume.Center, Is.EqualTo(new Vector3(3.15f, 4f, 4f)).Using(Comparer));
            Assert.That(volume.Size, Is.EqualTo(new Vector3(2.3f, 1.6f, 1.5f)).Using(Comparer));
        }

        [Test]
        public void ResolveHitVolume_MirrorsAcrossOriginWhenFacingLeft()
        {
            var volume = AttackModule.ResolveHitVolume(
                new Vector3(2f, 3f, 4f),
                facingSign: -1f,
                heightOffset: 1f,
                hitboxSize: new Vector3(2f, 1.6f, 1.5f),
                forwardOffset: 1.3f);

            Assert.That(volume.Center, Is.EqualTo(new Vector3(0.85f, 4f, 4f)).Using(Comparer));
            Assert.That(volume.Size, Is.EqualTo(new Vector3(2.3f, 1.6f, 1.5f)).Using(Comparer));
        }

        [Test]
        public void ResolveHitVolume_TreatsZeroFacingAsPositive()
        {
            var volume = AttackModule.ResolveHitVolume(
                Vector3.zero,
                facingSign: 0f,
                heightOffset: 1f,
                hitboxSize: new Vector3(2f, 1.6f, 1.5f),
                forwardOffset: 1.3f);

            Assert.That(volume.Center, Is.EqualTo(new Vector3(1.15f, 1f, 0f)).Using(Comparer));
        }

        [Test]
        public void ResolveHitVolume_DropsCoverageBehindTheOrigin()
        {
            // Authored span is [-0.6, 1.4]. The swing begins at the origin.
            var volume = AttackModule.ResolveHitVolume(
                Vector3.zero,
                facingSign: 1f,
                heightOffset: 1f,
                hitboxSize: new Vector3(2f, 1.4f, 1f),
                forwardOffset: 0.4f);

            Assert.That(volume.Center, Is.EqualTo(new Vector3(0.7f, 1f, 0f)).Using(Comparer));
            Assert.That(volume.Size, Is.EqualTo(new Vector3(1.4f, 1.4f, 1f)).Using(Comparer));
        }

        [Test]
        public void ResolveHitVolume_ExtraForwardReachDoesNotReopenTheGap()
        {
            var volume = AttackModule.ResolveHitVolume(
                Vector3.zero,
                facingSign: 1f,
                heightOffset: 1f,
                hitboxSize: new Vector3(2f, 1.6f, 1.5f),
                forwardOffset: 2f);

            Assert.That(volume.Center, Is.EqualTo(new Vector3(1.5f, 1f, 0f)).Using(Comparer));
            Assert.That(volume.Size.x, Is.EqualTo(3f).Within(0.0001f));
        }
    }

    public class AttackModulePassThroughHitTests
    {
        private GameObject player;
        private GameObject enemy;
        private AttackModule attack;
        private HealthBehaviour enemyHealth;

        [SetUp]
        public void SetUp()
        {
            this.player = new GameObject("AttackPlayer");
            this.player.SetActive(false);
            this.attack = this.player.AddComponent<AttackModule>();
            SetField(this.attack, "hitboxSize", new Vector3(2f, 1.6f, 1.5f));
            SetField(this.attack, "hitboxForwardOffset", 1.3f);
            SetField(this.attack, "hitboxHeightOffset", 1f);
            this.player.SetActive(true);

            this.enemy = new GameObject("PassedThroughEnemy");
            this.enemy.SetActive(false);
            var capsule = this.enemy.AddComponent<CapsuleCollider>();
            capsule.radius = 0.35f;
            capsule.height = 1.4f;
            capsule.center = new Vector3(0f, 0.7f, 0f);
            this.enemyHealth = this.enemy.AddComponent<HealthBehaviour>();
            InvokeMessage(this.enemyHealth, "Awake");
            this.enemy.SetActive(true);
            Assert.That(this.enemyHealth.Health, Is.Not.Null);
            this.PlaceEnemy(0f);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.player != null)
            {
                Object.DestroyImmediate(this.player);
            }

            if (this.enemy != null)
            {
                Object.DestroyImmediate(this.enemy);
            }
        }

        [Test]
        public void Swing_HitsEnemyWhoseBodyCrossesTheOriginButMissedTheOldGap()
        {
            // Patrol body radius is 0.35. Centered 0.1 behind the player, it reaches
            // only to x=0.25. The old near face was at x=0.3, so the swing missed.
            this.PlaceEnemy(-0.1f);

            this.Swing(facingSign: 1);

            Assert.That(this.enemyHealth.Health.Current.Value, Is.LessThan(100f));
        }

        [Test]
        public void Swing_FacingLeft_HitsEnemyWhoseBodyCrossesTheOrigin()
        {
            this.PlaceEnemy(0.1f);

            this.Swing(facingSign: -1);

            Assert.That(this.enemyHealth.Health.Current.Value, Is.LessThan(100f));
        }

        [Test]
        public void Swing_StillHitsAnEnemyInFront()
        {
            this.PlaceEnemy(1.5f);

            this.Swing(facingSign: 1);

            Assert.That(this.enemyHealth.Health.Current.Value, Is.LessThan(100f));
        }

        [Test]
        public void Swing_MissesEnemyThatDoesNotCrossTheOrigin()
        {
            this.PlaceEnemy(-1.2f);

            this.Swing(facingSign: 1);

            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(100f));
        }

        private void PlaceEnemy(float x)
        {
            this.enemy.transform.position = new Vector3(x, 0f, 0f);
            Physics.SyncTransforms();
        }

        private void Swing(int facingSign)
        {
            this.attack.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = facingSign,
                DeltaTime = 0.016f,
            });
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }
    }
}

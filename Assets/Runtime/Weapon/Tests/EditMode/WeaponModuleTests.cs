using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapon
{
    public class WeaponModuleResetTests
    {
        [Test]
        public void Reset_ClearsDamageModifiers_ThenRestoresSerializedBase()
        {
            var go = new GameObject(nameof(Reset_ClearsDamageModifiers_ThenRestoresSerializedBase));
            var weapon = go.AddComponent<WeaponModule>();
            var stat = weapon.Damage as Stat;
            Assert.That(stat, Is.Not.Null);
            var serializedBase = stat.Base;

            stat.Base += 8f;
            stat.AddModifier(new StatModifier(
                new PriorityModifierGroup(0),
                ModifierStackingMode.Additive,
                5f,
                go));

            weapon.Reset();

            Assert.That(stat.Base, Is.EqualTo(serializedBase).Within(0.001f));
            Assert.That(stat.Value, Is.EqualTo(serializedBase).Within(0.001f));
            Assert.That(stat.Modifiers.Count, Is.EqualTo(0));
            Assert.That(weapon.IsEvolved, Is.False);

            Object.DestroyImmediate(go);
        }
    }

    public class WeaponModuleSwingTests
    {
        private GameObject player;
        private GameObject enemy;
        private WeaponModule weapon;
        private HealthBehaviour enemyHealth;

        [SetUp]
        public void SetUp()
        {
            this.player = new GameObject("AttackPlayer");
            this.player.SetActive(false);
            this.weapon = this.player.AddComponent<WeaponModule>();
            WeaponCast.Populate(this.player);
            var resolver = this.player.GetComponent<ForwardBoxResolver>();
            resolver.HitboxSize = new Vector3(2f, 1.6f, 1.5f);
            resolver.ForwardOffset = 1.3f;
            resolver.HeightOffset = 1f;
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

        [Test]
        public void Swing_HitsEachTargetOnceAcrossTheWindow()
        {
            this.PlaceEnemy(1.5f);
            this.Swing(facingSign: 1);
            var afterFirst = this.enemyHealth.Health.Current.Value;
            Assert.That(afterFirst, Is.LessThan(100f));

            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                FacingSign = 1,
                DeltaTime = 0.016f,
            });

            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(afterFirst));
        }

        [Test]
        public void SuppressAttack_DoesNotEnterFiring()
        {
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                SuppressAttack = true,
                DeltaTime = 0.016f,
            });

            Assert.That(this.weapon.IsAttacking, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void SecondPress_DuringRecovery_DoesNotSwing()
        {
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.2f,
            });

            Assert.That(this.weapon.IsAttacking, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));

            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            });

            Assert.That(this.weapon.IsAttacking, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));
        }

        private void PlaceEnemy(float x)
        {
            this.enemy.transform.position = new Vector3(x, 0f, 0f);
            Physics.SyncTransforms();
        }

        private void Swing(int facingSign)
        {
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = facingSign,
                DeltaTime = 0.016f,
            });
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

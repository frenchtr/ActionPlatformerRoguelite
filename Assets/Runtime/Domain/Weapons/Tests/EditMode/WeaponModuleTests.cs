using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapons
{
    public class WeaponModuleResetTests
    {
        [Test]
        public void Reset_ClearsDamageModifiers_ThenRestoresSerializedBase()
        {
            var go = new GameObject(nameof(Reset_ClearsDamageModifiers_ThenRestoresSerializedBase));
            var weapon = go.AddComponent<WeaponModule>();
            Assert.That(weapon.Damage, Is.Not.Null);
            var stat = go.GetComponent<PlayerStatGraphBehaviour>().Graph.AttackPowerStat;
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
            Assert.That(weapon.Damage, Is.Not.InstanceOf<Stat>());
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
            var resolver = this.player.GetComponentInChildren<ForwardBoxResolver>(true);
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

            this.ResolveSwing(facingSign: 1);

            Assert.That(this.enemyHealth.Health.Current.Value, Is.LessThan(100f));
        }

        [Test]
        public void Swing_FacingLeft_HitsEnemyWhoseBodyCrossesTheOrigin()
        {
            this.PlaceEnemy(0.1f);

            this.ResolveSwing(facingSign: -1);

            Assert.That(this.enemyHealth.Health.Current.Value, Is.LessThan(100f));
        }

        [Test]
        public void Swing_StillHitsAnEnemyInFront()
        {
            this.PlaceEnemy(1.5f);

            this.ResolveSwing(facingSign: 1);

            Assert.That(this.enemyHealth.Health.Current.Value, Is.LessThan(100f));
        }

        [Test]
        public void Swing_MissesEnemyThatDoesNotCrossTheOrigin()
        {
            this.PlaceEnemy(-1.2f);

            this.ResolveSwing(facingSign: 1);

            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(100f));
        }

        [Test]
        public void Swing_HitsEachTargetOnceAcrossTheWindow()
        {
            this.PlaceEnemy(1.5f);
            this.ResolveSwing(facingSign: 1);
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
        public void WindupReduction_ShortensTheSwingWindup_AndFloors()
        {
            var windup = this.player.GetComponentInChildren<TimedWindup>(true);
            windup.SetDuration(0.2f);

            this.weapon.ReduceWindupDuration(0.05f);
            Assert.That(windup.Duration, Is.EqualTo(0.15f).Within(0.001f));

            this.weapon.ReduceWindupDuration(1f);
            Assert.That(windup.Duration, Is.EqualTo(WeaponModule.MinimumWindupDuration).Within(0.001f));
        }

        [Test]
        public void Swing_LastsUntilTheActiveWindowCloses()
        {
            this.weapon.AddActiveDuration(0.1f);

            this.Swing(facingSign: 1);

            Assert.That(this.weapon.TryCopySwingTiming(out var untilImpact, out var followThrough), Is.True);
            Assert.That(this.weapon.IsAttacking, Is.True);
            Assert.That(untilImpact, Is.EqualTo(0.12f + 0.1f - 0.016f).Within(0.0001f));
            Assert.That(followThrough, Is.EqualTo(0f));
        }

        [Test]
        public void Recovery_PlaysTheRestOfTheSwingAfterImpact()
        {
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = 0.2f,
            });

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));
            Assert.That(this.weapon.TryCopySwingTiming(out var untilImpact, out var followThrough), Is.True);
            Assert.That(untilImpact, Is.EqualTo(0f));
            Assert.That(followThrough, Is.EqualTo(0.23f).Within(0.0001f));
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
        public void SecondPress_DuringRecovery_BuffersUntilIdle()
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

            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                FacingSign = 1,
                DeltaTime = 0.3f,
            });

            Assert.That(this.weapon.IsAttacking, Is.True);
        }

        [Test]
        public void Swing_FacingLeft_LocksThatSideWhenTheHitOpens()
        {
            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = -1,
                DeltaTime = 0.016f,
            };

            this.weapon.BeforeUpdate(context);

            Assert.That(this.weapon.IsAttacking, Is.True);
            Assert.That(context.LockFacing, Is.True);
            Assert.That(context.FacingSign, Is.EqualTo(-1));
            Assert.That(this.weapon.FacingSign, Is.EqualTo(-1));
        }

        [Test]
        public void Windup_FacingLeft_LocksTheHitToThatSide()
        {
            var windup = this.player.GetComponentInChildren<TimedWindup>(true);
            windup.SetDuration(0.05f);

            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = -1,
                DeltaTime = 0.016f,
            };
            this.weapon.BeforeUpdate(context);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
            Assert.That(context.LockFacing, Is.False);
            Assert.That(context.FacingSign, Is.EqualTo(-1));

            context.Command = default;
            context.DeltaTime = 0.05f;
            this.weapon.BeforeUpdate(context);

            Assert.That(this.weapon.IsAttacking, Is.True);
            Assert.That(context.LockFacing, Is.True);
            Assert.That(context.FacingSign, Is.EqualTo(-1));
            Assert.That(this.weapon.FacingSign, Is.EqualTo(-1));

            context.DeltaTime = 0.016f;
            this.weapon.BeforeUpdate(context);

            Assert.That(this.weapon.IsAttacking, Is.True);
            Assert.That(context.LockFacing, Is.True);
            Assert.That(context.FacingSign, Is.EqualTo(-1));
        }

        [Test]
        public void Windup_DelaysFiringUntilTheWindupElapses()
        {
            var windup = this.player.GetComponentInChildren<TimedWindup>(true);
            windup.SetDuration(0.08f);

            this.Swing(facingSign: 1);

            Assert.That(this.weapon.IsAttacking, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
            Assert.That(this.weapon.TryCopySwingTiming(out var untilImpact, out var followThrough), Is.True);
            Assert.That(untilImpact, Is.EqualTo(0.08f - 0.016f + 0.12f).Within(0.0001f));
            Assert.That(followThrough, Is.EqualTo(0f));
        }

        [Test]
        public void Idle_HasNoSwingClock()
        {
            Assert.That(this.weapon.TryCopySwingTiming(out var untilImpact, out var followThrough), Is.False);
            Assert.That(untilImpact, Is.EqualTo(0f));
            Assert.That(followThrough, Is.EqualTo(0f));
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

        private void ResolveSwing(int facingSign)
        {
            this.Swing(facingSign);
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                FacingSign = facingSign,
                DeltaTime = 1f,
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

    public class WeaponSwingClockTests
    {
        [Test]
        public void Windup_ReachesImpactAfterTheActiveWindow()
        {
            WeaponSwingClock.Copy(AbilityState.Windup, 0.1f, 0f, 0.12f, out var untilImpact, out var followThrough);

            Assert.That(untilImpact, Is.EqualTo(0.22f).Within(0.0001f));
            Assert.That(followThrough, Is.EqualTo(0f));
        }

        [Test]
        public void Idle_LeavesBothClocksAtZero()
        {
            WeaponSwingClock.Copy(AbilityState.Idle, 1f, 1f, 1f, out var untilImpact, out var followThrough);

            Assert.That(untilImpact, Is.EqualTo(0f));
            Assert.That(followThrough, Is.EqualTo(0f));
        }
    }
}

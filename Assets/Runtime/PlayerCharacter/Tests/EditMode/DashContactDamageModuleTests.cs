using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class DashContactDamageModuleTests
    {
        private GameObject player;
        private GameObject enemy;
        private HealthBehaviour playerHealth;
        private HealthBehaviour enemyHealth;
        private DashModule dash;
        private DashContactDamageModule contact;
        private CharacterMovementController movement;

        [SetUp]
        public void SetUp()
        {
            this.player = new GameObject("DashContactPlayer");
            this.player.SetActive(false);
            this.playerHealth = this.player.AddComponent<HealthBehaviour>();
            this.movement = this.player.AddComponent<CharacterMovementController>();
            this.dash = this.player.AddComponent<DashModule>();
            this.contact = this.player.AddComponent<DashContactDamageModule>();
            this.dash.Duration = 0.12f;
            this.dash.Cooldown = 0.35f;
            this.dash.InvulnerabilityDelay = 0f;
            this.dash.InvulnerabilityDuration = 0.12f;
            SetField(this.contact, "hitboxSize", new Vector3(2f, 2f, 2f));
            SetField(this.contact, "hitboxOffset", new Vector3(0f, 1f, 0f));
            SetField(this.contact, "exitClearanceFailSafe", 0.2f);

            InvokeMessage(this.playerHealth, "Awake");
            InvokeMessage(this.dash, "Awake");
            InvokeMessage(this.contact, "Awake");
            this.player.SetActive(true);

            this.enemy = new GameObject("DashContactEnemy");
            this.enemy.transform.position = new Vector3(0.5f, 0f, 0f);
            var box = this.enemy.AddComponent<BoxCollider>();
            box.size = new Vector3(1f, 2f, 1f);
            box.center = new Vector3(0f, 1f, 0f);
            this.enemyHealth = this.enemy.AddComponent<HealthBehaviour>();
            InvokeMessage(this.enemyHealth, "Awake");
            Physics.SyncTransforms();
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
        public void Dash_WithoutEnable_DoesNotDamageEnemy()
        {
            this.SimulateDashFrame();
            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(100f));
        }

        [Test]
        public void Dash_WithEnable_DamagesOverlappingEnemyOnce()
        {
            this.contact.Enable(10f);
            this.SimulateDashFrame();
            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(90f));

            this.TickDash(0.016f);
            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(90f));
        }

        [Test]
        public void SecondDash_CanDamageSameEnemyAgain()
        {
            this.contact.Enable(10f);
            this.SimulateDashFrame();
            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(90f));

            this.FinishDash();
            this.SimulateDashFrame();
            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(80f));
        }

        [Test]
        public void EnabledDash_StillGrantsIFrames()
        {
            this.contact.Enable(10f);
            this.SimulateDashFrame();
            Assert.That(this.dash.IsDashing, Is.True);
            Assert.That(this.playerHealth.Health.IsInvulnerable, Is.True);

            this.playerHealth.Health.TakeDamage(null, 5f, null);
            Assert.That(this.playerHealth.Health.Current.Value, Is.EqualTo(100f));
        }

        [Test]
        public void EnabledDash_PassesThroughDamageables_UntilDashEnds()
        {
            this.contact.Enable(10f);
            Assert.That(this.movement.IgnoreDamageableColliders, Is.False);

            this.SimulateDashFrame();
            Assert.That(this.movement.IgnoreDamageableColliders, Is.True);

            this.FinishDash();
            // Pass-through clears on the next BeforeUpdate after dash ends.
            this.contact.BeforeUpdate(new CharacterSimulationContext
            {
                Command = default,
                Motor = new CharacterMotorSnapshot { IsStableOnGround = true },
                DeltaTime = 0.016f,
                FacingSign = 1,
            });
            Assert.That(this.movement.IgnoreDamageableColliders, Is.False);
        }

        [Test]
        public void DashWithoutEnable_DoesNotPassThroughDamageables()
        {
            this.SimulateDashFrame();
            Assert.That(this.movement.IgnoreDamageableColliders, Is.False);
        }

        [Test]
        public void EnabledDash_DefersEnd_WhileOverlappingDamageable()
        {
            this.contact.Enable(10f);
            this.SimulateDashFrame();

            this.TickDash(this.dash.Duration);
            Assert.That(this.dash.IsDashing, Is.True, "Dash should keep going while still inside an enemy.");
            Assert.That(this.movement.IgnoreDamageableColliders, Is.True);
        }

        [Test]
        public void EnabledDash_Ends_WhenOverlapClearsAfterDuration()
        {
            this.contact.Enable(10f);
            this.SimulateDashFrame();
            this.TickDash(this.dash.Duration);
            Assert.That(this.dash.IsDashing, Is.True);

            this.enemy.transform.position = new Vector3(50f, 0f, 0f);
            Physics.SyncTransforms();

            this.TickDash(0.016f);
            Assert.That(this.dash.IsDashing, Is.False);
        }

        [Test]
        public void EnabledDash_Ends_WhenExitClearanceFailSafeElapses()
        {
            this.contact.Enable(10f);
            SetField(this.contact, "exitClearanceFailSafe", 0.05f);
            this.SimulateDashFrame();

            this.TickDash(this.dash.Duration + 0.05f + 0.001f);
            Assert.That(this.dash.IsDashing, Is.False);
        }

        [Test]
        public void DisabledDash_EndsAtDuration_EvenWhenOverlapping()
        {
            this.SimulateDashFrame();
            this.TickDash(this.dash.Duration + 0.001f);
            Assert.That(this.dash.IsDashing, Is.False);
        }

        private void SimulateDashFrame()
        {
            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand { DashDown = true },
                Motor = new CharacterMotorSnapshot { IsStableOnGround = true },
                DeltaTime = 0.016f,
                FacingSign = 1,
            };
            var velocity = Vector3.zero;
            this.dash.ContributeVelocity(context, ref velocity);
            this.contact.AfterUpdate(context);
            this.dash.AfterUpdate(context);
        }

        private void TickDash(float deltaTime)
        {
            var context = new CharacterSimulationContext
            {
                Command = default,
                Motor = new CharacterMotorSnapshot { IsStableOnGround = true },
                DeltaTime = deltaTime,
                FacingSign = 1,
            };
            this.contact.AfterUpdate(context);
            this.dash.AfterUpdate(context);
        }

        private void FinishDash()
        {
            // Move the enemy away so clearance deferral does not keep the dash alive.
            if (this.enemy != null)
            {
                this.enemy.transform.position = new Vector3(50f, 0f, 0f);
                Physics.SyncTransforms();
            }

            this.TickDash(this.dash.Duration + 0.1f);
            Assert.That(this.dash.IsDashing, Is.False);

            // Clear dash cooldown so the next dash can start immediately.
            SetField(this.dash, "cooldownRemaining", 0f);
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
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}' on {target.GetType().Name}");
            method.Invoke(target, null);
        }
    }
}

using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class BlockModuleChipTests
    {
        private GameObject go;
        private HealthBehaviour healthBehaviour;
        private BlockModule block;

        [SetUp]
        public void SetUp()
        {
            this.go = new GameObject("BlockChipPlayer");
            this.go.SetActive(false);
            this.healthBehaviour = this.go.AddComponent<HealthBehaviour>();
            this.block = this.go.AddComponent<BlockModule>();
            this.block.ChipDamageFraction = 0.5f;

            InvokeMessage(this.healthBehaviour, "Awake");
            InvokeMessage(this.block, "Awake");
            this.go.SetActive(true);
            InvokeMessage(this.block, "OnEnable");

            Assert.That(this.healthBehaviour.Health, Is.Not.Null);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.go != null)
            {
                Object.DestroyImmediate(this.go);
            }
        }

        [Test]
        public void NotBlocking_TakesFullDamage()
        {
            this.SetBlocking(false);
            this.healthBehaviour.Health.TakeDamage(null, 20f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(80f));
        }

        [Test]
        public void HoldBlocking_AppliesChipFraction()
        {
            this.SetBlocking(true);
            this.healthBehaviour.Health.TakeDamage(null, 20f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(90f));
        }

        [Test]
        public void HoldBlocking_OutsideTimedArm_DoesNotFullyPreventDamage()
        {
            this.block.FullBlockArmed = false;
            this.SetBlocking(true);
            this.healthBehaviour.Health.TakeDamage(null, 10f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(95f));
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.LessThan(100f));
        }

        [Test]
        public void FullBlockArmedHook_FullyMitigatesWhileBlocking()
        {
            // Extension point for APR-145: arming is out of scope, but the hook must work.
            this.block.FullBlockArmed = true;
            this.SetBlocking(true);
            this.healthBehaviour.Health.TakeDamage(null, 20f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(100f));
        }

        [Test]
        public void FullBlockArmed_WithoutHolding_DoesNotMitigate()
        {
            this.block.FullBlockArmed = true;
            this.SetBlocking(false);
            this.healthBehaviour.Health.TakeDamage(null, 20f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(80f));
        }

        [Test]
        public void CustomChipFraction_IsApplied()
        {
            this.block.ChipDamageFraction = 0.25f;
            this.SetBlocking(true);
            this.healthBehaviour.Health.TakeDamage(null, 40f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(90f));
        }

        [Test]
        public void OnDisable_StopsMitigation()
        {
            this.SetBlocking(true);
            InvokeMessage(this.block, "OnDisable");
            this.healthBehaviour.Health.TakeDamage(null, 20f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(80f));
        }

        [Test]
        public void HoldBlocking_ShowsAndHidesGuardFeedback()
        {
            var feedback = this.go.AddComponent<BlockGuardFeedback>();
            InvokeMessage(feedback, "Awake");

            // Re-resolve via Awake so BlockModule picks up the feedback component.
            var feedbackField = typeof(BlockModule).GetField(
                "guardFeedback",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(feedbackField, Is.Not.Null);
            feedbackField.SetValue(this.block, feedback);

            this.SetBlocking(true);
            Assert.That(feedback.IsShown, Is.True);

            this.SetBlocking(false);
            Assert.That(feedback.IsShown, Is.False);
        }

        private void SetBlocking(bool blocking)
        {
            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand { BlockHeld = blocking },
                Motor = new CharacterMotorSnapshot { IsStableOnGround = true },
                DeltaTime = 0.016f,
                FacingSign = 1,
            };
            this.block.BeforeUpdate(context);
            Assert.That(this.block.IsBlocking, Is.EqualTo(blocking));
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

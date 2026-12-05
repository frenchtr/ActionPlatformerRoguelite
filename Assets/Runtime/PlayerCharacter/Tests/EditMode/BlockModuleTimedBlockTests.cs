using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class BlockModuleTimedBlockTests
    {
        private GameObject go;
        private HealthBehaviour healthBehaviour;
        private BlockModule block;
        private FakeWindowSource window;

        [SetUp]
        public void SetUp()
        {
            this.go = new GameObject("BlockPlayer");
            this.go.SetActive(false);
            this.healthBehaviour = this.go.AddComponent<HealthBehaviour>();
            this.block = this.go.AddComponent<BlockModule>();
            this.block.ChipDamageFraction = 0.5f;
            this.window = new FakeWindowSource();

            this.block.WindowSourcesFinder = () => new IPreImpactDefenseWindowSource[] { this.window };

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
            this.TickBlock(blockHeld: false, blockDown: false);
            this.healthBehaviour.Health.TakeDamage(null, 20f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(80f));
        }

        [Test]
        public void HoldBlockOutsideWindow_AppliesChip()
        {
            this.window.InWindow = false;
            this.TickBlock(blockHeld: true, blockDown: true);

            Assert.That(this.block.IsBlocking, Is.True);
            Assert.That(this.block.FullBlockArmed, Is.False);

            this.healthBehaviour.Health.TakeDamage(null, 20f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(90f));
        }

        [Test]
        public void TimedBlock_ArmedInWindowAndHeld_FullyMitigates()
        {
            this.window.InWindow = true;
            this.TickBlock(blockHeld: true, blockDown: true);

            Assert.That(this.block.FullBlockArmed, Is.True);

            this.window.InWindow = false;
            this.TickBlock(blockHeld: true, blockDown: false);

            this.healthBehaviour.Health.TakeDamage(this.window, 20f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(100f));
            Assert.That(this.block.FullBlockArmed, Is.False);
        }

        [Test]
        public void TimedBlock_RequiresStartInsideWindow_NotJustHoldThroughIt()
        {
            this.window.InWindow = false;
            this.TickBlock(blockHeld: true, blockDown: true);
            Assert.That(this.block.FullBlockArmed, Is.False);

            this.window.InWindow = true;
            this.TickBlock(blockHeld: true, blockDown: false);
            Assert.That(this.block.FullBlockArmed, Is.False);

            this.healthBehaviour.Health.TakeDamage(null, 20f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(90f));
        }

        [Test]
        public void ReleaseBlock_ClearsTimedArm_AndAllowsFullDamage()
        {
            this.window.InWindow = true;
            this.TickBlock(blockHeld: true, blockDown: true);
            Assert.That(this.block.FullBlockArmed, Is.True);

            this.TickBlock(blockHeld: false, blockDown: false);
            Assert.That(this.block.IsBlocking, Is.False);
            Assert.That(this.block.FullBlockArmed, Is.False);

            this.healthBehaviour.Health.TakeDamage(null, 20f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(80f));
        }

        [Test]
        public void TryArmTimedBlock_RejectsSourceOutsideWindow()
        {
            this.window.InWindow = false;
            Assert.That(this.block.TryArmTimedBlock(this.window), Is.False);
            Assert.That(this.block.FullBlockArmed, Is.False);
        }

        [Test]
        public void HoldBlocking_ShowsAndHidesGuardFeedback()
        {
            var feedback = this.go.AddComponent<BlockGuardFeedback>();
            InvokeMessage(feedback, "Awake");

            var feedbackField = typeof(BlockModule).GetField(
                "guardFeedback",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(feedbackField, Is.Not.Null);
            feedbackField.SetValue(this.block, feedback);

            this.TickBlock(blockHeld: true, blockDown: true);
            Assert.That(feedback.IsShown, Is.True);

            this.TickBlock(blockHeld: false, blockDown: false);
            Assert.That(feedback.IsShown, Is.False);
        }

        private void TickBlock(bool blockHeld, bool blockDown)
        {
            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand
                {
                    BlockHeld = blockHeld,
                    BlockDown = blockDown,
                },
                DeltaTime = 0.016f,
                FacingSign = 1,
            };
            this.block.BeforeUpdate(context);
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}' on {target.GetType().Name}");
            method.Invoke(target, null);
        }

        private sealed class FakeWindowSource : IPreImpactDefenseWindowSource, IDamageSource
        {
            public bool InWindow { get; set; }

            public float Remaining { get; set; } = 0.15f;

            public bool IsInPreImpactDefenseWindow => this.InWindow;

            public float RemainingPreImpactDefenseWindow => this.InWindow ? this.Remaining : 0f;
        }
    }
}

using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class AdvanceModuleTests
    {
        private GameObject go;
        private HealthBehaviour healthBehaviour;
        private AdvanceModule advance;

        [SetUp]
        public void SetUp()
        {
            this.go = new GameObject("AdvancePlayer");
            this.go.SetActive(false);
            this.healthBehaviour = this.go.AddComponent<HealthBehaviour>();
            this.advance = this.go.AddComponent<AdvanceModule>();
            this.advance.AdvanceSpeed = 7f;
            this.advance.Duration = 0.25f;
            this.advance.Cooldown = 0.65f;

            InvokeMessage(this.healthBehaviour, "Awake");
            InvokeMessage(this.advance, "Awake");
            this.go.SetActive(true);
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
        public void Advance_MovesWithFacing_AndDoesNotGrantInvulnerability()
        {
            var context = this.Context(new CharacterCommand { AdvanceDown = true, MoveX = 1f }, facingSign: 1);
            var velocity = Vector3.zero;
            this.advance.ContributeVelocity(context, ref velocity);

            Assert.That(this.advance.IsAdvancing, Is.True);
            Assert.That(velocity.x, Is.EqualTo(this.advance.AdvanceSpeed).Within(0.001f));
            Assert.That(this.healthBehaviour.Health.IsInvulnerable, Is.False);

            this.healthBehaviour.Health.TakeDamage(null, 5f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(95f));
        }

        [Test]
        public void Cooldown_BlocksASecondAdvance()
        {
            var start = this.Context(new CharacterCommand { AdvanceDown = true }, facingSign: 1);
            var velocity = Vector3.zero;
            this.advance.ContributeVelocity(start, ref velocity);
            Assert.That(this.advance.IsAdvancing, Is.True);

            this.advance.AfterUpdate(this.Context(default, facingSign: 1, deltaTime: this.advance.Duration));
            Assert.That(this.advance.IsAdvancing, Is.False);

            velocity = Vector3.zero;
            this.advance.ContributeVelocity(
                this.Context(new CharacterCommand { AdvanceDown = true }, facingSign: 1),
                ref velocity);
            Assert.That(this.advance.IsAdvancing, Is.False);

            this.advance.BeforeUpdate(this.Context(default, facingSign: 1, deltaTime: this.advance.Cooldown));
            velocity = Vector3.zero;
            this.advance.ContributeVelocity(
                this.Context(new CharacterCommand { AdvanceDown = true }, facingSign: 1),
                ref velocity);
            Assert.That(this.advance.IsAdvancing, Is.True);
        }

        [Test]
        public void AttackCommitted_RefusesAdvance()
        {
            var context = this.Context(new CharacterCommand { AdvanceDown = true }, facingSign: 1);
            context.AttackCommitted = true;
            var velocity = Vector3.zero;
            this.advance.ContributeVelocity(context, ref velocity);
            Assert.That(this.advance.IsAdvancing, Is.False);
        }

        private CharacterSimulationContext Context(
            CharacterCommand command,
            int facingSign,
            float deltaTime = 0.016f)
        {
            return new CharacterSimulationContext
            {
                Command = command,
                Motor = new CharacterMotorSnapshot { IsStableOnGround = true },
                DeltaTime = deltaTime,
                FacingSign = facingSign,
            };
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

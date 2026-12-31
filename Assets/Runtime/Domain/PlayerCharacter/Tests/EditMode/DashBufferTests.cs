using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class DashBufferTests
    {
        private const float StepSeconds = 0.02f;

        private GameObject go;
        private DashModule dash;
        private BackstepModule backstep;

        [SetUp]
        public void SetUp()
        {
            this.go = new GameObject(nameof(DashBufferTests));
            this.dash = this.go.AddComponent<DashModule>();
            this.backstep = this.go.AddComponent<BackstepModule>();
            this.dash.DashSpeed = 18f;
            this.dash.Duration = 0.12f;
            this.dash.Cooldown = 0.35f;
            this.dash.BufferTime = 0.1f;
            this.dash.InvulnerabilityDuration = 0f;
            this.backstep.Duration = 0.08f;
            this.backstep.Cooldown = 0.45f;
            this.backstep.InvulnerabilityDuration = 0f;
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
        public void PressDuringTheLastBufferWindow_StartsWhenCooldownClears()
        {
            this.RunDashToCompletion();
            this.Advance(0.26f);
            this.Step(new CharacterCommand { DashDown = true });

            Assert.That(this.dash.IsDashing, Is.False);
            this.Advance(0.1f);

            Assert.That(this.dash.IsDashing, Is.True);
        }

        [Test]
        public void PressEarlierThanTheBuffer_DoesNotStartTheDash()
        {
            this.RunDashToCompletion();
            this.Step(new CharacterCommand { DashDown = true });
            this.Advance(0.12f);

            Assert.That(this.dash.IsDashing, Is.False);
            this.Advance(0.3f);

            Assert.That(this.dash.IsDashing, Is.False);
        }

        [Test]
        public void PressDuringShortBackstep_StartsWhenTheBackstepEndsInsideTheBuffer()
        {
            this.backstep.Duration = 0.08f;
            this.Step(new CharacterCommand { BackstepDown = true });
            Assert.That(this.backstep.IsBackstepping, Is.True);

            this.Step(new CharacterCommand { DashDown = true });
            Assert.That(this.dash.IsDashing, Is.False);

            this.Advance(0.12f);

            Assert.That(this.backstep.IsBackstepping, Is.False);
            Assert.That(this.dash.IsDashing, Is.True);
        }

        [Test]
        public void PressDuringLongBackstep_DoesNotStartAfterTheBufferExpires()
        {
            this.backstep.Duration = 0.2f;
            this.Step(new CharacterCommand { BackstepDown = true });
            this.Step(new CharacterCommand { DashDown = true });
            this.Advance(0.24f);

            Assert.That(this.backstep.IsBackstepping, Is.False);
            Assert.That(this.dash.IsDashing, Is.False);
        }

        [Test]
        public void OnePress_DoesNotStartASecondDash()
        {
            var starts = 0;
            var wasDashing = false;
            this.Step(new CharacterCommand { DashDown = true });
            this.CountStart(ref starts, ref wasDashing);

            var remaining = this.dash.Duration + this.dash.Cooldown + this.dash.BufferTime + 0.1f;
            while (remaining > 0.0001f)
            {
                var step = Mathf.Min(StepSeconds, remaining);
                this.Step(default, step);
                this.CountStart(ref starts, ref wasDashing);
                remaining -= step;
            }

            Assert.That(starts, Is.EqualTo(1));
            Assert.That(this.dash.IsDashing, Is.False);
        }

        [Test]
        public void CooldownChange_KeepsTravelNearTwoPointOneSix()
        {
            this.dash.Cooldown = 0.35f;
            const float step = 0.02f;
            var distance = 0f;
            var velocity = this.Step(new CharacterCommand { DashDown = true }, step);
            distance += velocity.x * step;

            var guard = 0;
            while (this.dash.IsDashing && guard < 20)
            {
                velocity = this.Step(default, step);
                distance += velocity.x * step;
                guard++;
            }

            Assert.That(this.dash.DashSpeed, Is.EqualTo(18f));
            Assert.That(this.dash.Duration, Is.EqualTo(0.12f));
            Assert.That(distance, Is.EqualTo(2.16f).Within(0.02f));
        }

        [Test]
        public void PlayerPrefab_UsesTheShorterCooldownAndKeepsTravel()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/Content/PlayerCharacter/PlayerCharacter.prefab");
            var tuned = prefab.GetComponent<DashModule>();
            var afterimage = prefab.GetComponent<DashAfterimage>();

            Assert.That(tuned.DashSpeed, Is.EqualTo(36f));
            Assert.That(tuned.Duration, Is.EqualTo(0.12f));
            Assert.That(tuned.Cooldown, Is.EqualTo(0.35f));
            Assert.That(tuned.BufferTime, Is.EqualTo(0.1f));
            Assert.That(afterimage, Is.Not.Null);
            Assert.That(afterimage.Hologram, Is.Not.Null);
            Assert.That(afterimage.Hologram.shader.name, Is.EqualTo("ActionPlatformerRoguelite/DashHologram"));
            Assert.That(afterimage.SampleInterval, Is.EqualTo(0.01f));
            Assert.That(afterimage.FadeDuration, Is.EqualTo(0.2f));
        }

        private void RunDashToCompletion()
        {
            if (!this.dash.IsDashing)
            {
                this.Step(new CharacterCommand { DashDown = true });
            }

            var guard = 0;
            while (this.dash.IsDashing && guard < 40)
            {
                this.Step(default);
                guard++;
            }

            Assert.That(this.dash.IsDashing, Is.False);
        }

        private void Advance(float seconds)
        {
            var remaining = seconds;
            while (remaining > 0.0001f)
            {
                var step = Mathf.Min(StepSeconds, remaining);
                this.Step(default, step);
                remaining -= step;
            }
        }

        private Vector3 Step(CharacterCommand command)
        {
            return this.Step(command, StepSeconds);
        }

        private Vector3 Step(CharacterCommand command, float deltaTime)
        {
            var context = new CharacterSimulationContext
            {
                Command = command,
                Motor = new CharacterMotorSnapshot { IsStableOnGround = true },
                DeltaTime = deltaTime,
                FacingSign = 1,
            };
            var velocity = Vector3.zero;
            CharacterMovementController.Simulate(
                context,
                new List<CharacterModule> { this.dash, this.backstep },
                Vector3.zero,
                ref velocity);
            return velocity;
        }

        private void CountStart(ref int starts, ref bool wasDashing)
        {
            if (this.dash.IsDashing && !wasDashing)
            {
                starts++;
            }

            wasDashing = this.dash.IsDashing;
        }
    }
}

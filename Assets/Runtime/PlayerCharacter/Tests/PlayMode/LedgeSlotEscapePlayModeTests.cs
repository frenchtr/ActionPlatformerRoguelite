using System.Collections;
using KinematicCharacterController;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode.PlayerCharacter
{
    public class LedgeSlotEscapePlayModeTests
    {
        private GameObject fixture;
        private GameObject body;
        private ScriptedCharacterCommandSource input;
        private KinematicCharacterMotor motor;

        [TearDown]
        public void TearDown()
        {
            if (this.body != null)
            {
                Object.Destroy(this.body);
            }

            if (this.fixture != null)
            {
                Object.Destroy(this.fixture);
            }
        }

        [UnityTest]
        public IEnumerator JumpHeldTowardTheLeftLip_LandsOnTheTwoHighLedge()
        {
            this.BuildSlot(lipHeight: 2f, gapWidth: 1.1f);
            this.input.MoveX = -1f;
            this.input.JumpHeld = true;

            yield return this.Simulate(fixedFrames: 90);

            Assert.That(
                this.motor.TransientPosition.x,
                Is.LessThan(-0.5f),
                $"Expected to commit onto the left lip, but landed at {this.motor.TransientPosition}.");
            Assert.That(
                this.motor.TransientPosition.y,
                Is.GreaterThan(1.4f),
                $"Expected to stand on the 2-high lip, but height was {this.motor.TransientPosition.y}.");
        }

        [UnityTest]
        public IEnumerator NeutralHopInTheSlot_DoesNotRemainInTheHole()
        {
            this.BuildSlot(lipHeight: 2f, gapWidth: 1.1f);
            this.body.GetComponent<CharacterMovementController>().SetFacingSign(-1);
            this.input.MoveX = 0f;
            this.input.JumpHeld = true;

            yield return this.Simulate(fixedFrames: 90);

            Assert.That(
                Mathf.Abs(this.motor.TransientPosition.x),
                Is.GreaterThan(0.5f),
                $"A neutral hop should leave the slot. Position {this.motor.TransientPosition}.");
            Assert.That(this.motor.TransientPosition.y, Is.GreaterThan(1.4f));
        }

        [UnityTest]
        public IEnumerator AiMotion_LeavesLeapLandingsAlone()
        {
            this.BuildSlot(lipHeight: 2f, gapWidth: 1.1f);

            this.body.AddComponent<AIMotionModule>();

            Assert.That(
                this.body.GetComponent<CharacterMovementController>().LedgeSlotAssistEnabled,
                Is.False);
            yield return null;
        }

        private void BuildSlot(float lipHeight, float gapWidth)
        {
            this.fixture = new GameObject("LedgeSlotFixture");
            var halfGap = gapWidth * 0.5f;
            CreateBox(
                this.fixture.transform,
                "SlotFloor",
                new Vector3(0f, -0.5f, 0f),
                new Vector3(gapWidth, 1f, 4f));
            // Wide lips so a held direction cannot run off the end during the sample.
            CreateBox(
                this.fixture.transform,
                "LeftLip",
                new Vector3(-halfGap - 15f, lipHeight * 0.5f, 0f),
                new Vector3(30f, lipHeight, 4f));
            CreateBox(
                this.fixture.transform,
                "RightLip",
                new Vector3(halfGap + 15f, lipHeight * 0.5f, 0f),
                new Vector3(30f, lipHeight, 4f));

            this.body = new GameObject("SlotJumper");
            this.body.SetActive(false);
            var capsule = this.body.AddComponent<CapsuleCollider>();
            capsule.radius = 0.5f;
            capsule.height = 2f;
            capsule.center = new Vector3(0f, 1f, 0f);
            this.motor = this.body.AddComponent<KinematicCharacterMotor>();
            this.motor.Capsule = capsule;
            this.motor.MaxStableDistanceFromLedge = 0.5f;
            this.motor.MaxVelocityForLedgeSnap = 0f;
            this.motor.MaxStepHeight = 0.5f;
            this.motor.HasPlanarConstraint = true;
            this.motor.PlanarConstraintAxis = Vector3.forward;
            this.input = this.body.AddComponent<ScriptedCharacterCommandSource>();
            this.body.AddComponent<MoveModule>();
            this.body.AddComponent<JumpModule>();
            var controller = this.body.AddComponent<CharacterMovementController>();
            // These fixtures exercise the optional slot assist; production defaults it off.
            controller.LedgeSlotAssistEnabled = true;
            this.body.transform.position = new Vector3(0f, 0.02f, 0f);
            this.body.SetActive(true);
            controller.SetCommandSource(this.input);
            Assert.That(controller.LedgeSlotAssistEnabled, Is.True);
        }

        private IEnumerator Simulate(int fixedFrames)
        {
            for (var i = 0; i < 5; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            this.input.PressJump();
            for (var i = 0; i < fixedFrames; i++)
            {
                yield return new WaitForFixedUpdate();
            }
        }

        private static void CreateBox(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.position = center;
            box.transform.localScale = size;
        }
    }

    public sealed class ScriptedCharacterCommandSource : CharacterCommandSource
    {
        public float MoveX;
        public bool JumpHeld;
        private bool jumpDown;

        public void PressJump()
        {
            this.jumpDown = true;
        }

        protected override CharacterCommand OnConsume()
        {
            var command = new CharacterCommand
            {
                MoveX = this.MoveX,
                JumpDown = this.jumpDown,
                JumpHeld = this.JumpHeld || this.jumpDown,
            };
            this.jumpDown = false;
            return command;
        }
    }
}

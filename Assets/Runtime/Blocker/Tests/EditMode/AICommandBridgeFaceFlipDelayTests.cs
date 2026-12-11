using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Blocker.Tests.EditMode
{
    public class AICommandBridgeFaceFlipDelayTests
    {
        private GameObject body;
        private CharacterMovementController movement;
        private AICommandBridge bridge;

        [SetUp]
        public void SetUp()
        {
            this.body = new GameObject("BridgeBody");
            this.body.SetActive(false);
            this.movement = this.body.AddComponent<CharacterMovementController>();
            this.movement.SetFacingSign(1);
            this.bridge = this.body.AddComponent<AICommandBridge>();
            this.body.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.body != null)
            {
                Object.DestroyImmediate(this.body);
            }
        }

        [Test]
        public void DelayZero_FlipsImmediately()
        {
            this.bridge.FaceFlipDelaySeconds = 0f;
            this.bridge.FaceDirection(-1);
            Assert.That(this.bridge.FacingSign, Is.EqualTo(-1));
        }

        [Test]
        public void DelayHalfSecond_HoldsOldFacingUntilWaitElapses()
        {
            this.bridge.FaceFlipDelaySeconds = 0.5f;
            this.bridge.FaceDirection(-1);
            Assert.That(this.bridge.FacingSign, Is.EqualTo(1));

            this.bridge.TickFacing(0.49f);
            Assert.That(this.bridge.FacingSign, Is.EqualTo(1));

            this.bridge.TickFacing(0.02f);
            Assert.That(this.bridge.FacingSign, Is.EqualTo(-1));
        }

        [Test]
        public void SameSign_AppliesImmediately_AndCancelsPendingReverse()
        {
            this.bridge.FaceFlipDelaySeconds = 0.5f;
            this.bridge.FaceDirection(-1);
            Assert.That(this.bridge.FacingSign, Is.EqualTo(1));

            this.bridge.FaceDirection(1);
            Assert.That(this.bridge.FacingSign, Is.EqualTo(1));

            this.bridge.TickFacing(1f);
            Assert.That(this.bridge.FacingSign, Is.EqualTo(1));
        }
    }
}

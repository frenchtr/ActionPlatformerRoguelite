using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players.Tests.EditMode
{
    public class CharacterTurnaroundTests
    {
        [Test]
        public void ZeroDuration_SnapsOnRequest()
        {
            var turn = new CharacterTurnaround { Duration = 0f };
            turn.Request(-1);

            Assert.That(turn.FacingSign, Is.EqualTo(-1));
            Assert.That(turn.IsTurning, Is.False);
        }

        [Test]
        public void RequestedReverse_HoldsFacingUntilDurationElapses()
        {
            var turn = new CharacterTurnaround { Duration = 1.5f };
            turn.Request(-1);

            Assert.That(turn.IsTurning, Is.True);
            Assert.That(turn.FacingSign, Is.EqualTo(1));
            Assert.That(turn.TurnLeft, Is.True);

            Assert.That(turn.Tick(1.4f), Is.False);
            Assert.That(turn.FacingSign, Is.EqualTo(1));

            Assert.That(turn.Tick(0.2f), Is.True);
            Assert.That(turn.FacingSign, Is.EqualTo(-1));
            Assert.That(turn.IsTurning, Is.False);
        }

        [Test]
        public void ClipFallback_SlerpsYawAroundUp()
        {
            var turn = new CharacterTurnaround { Duration = 1f };
            turn.Request(-1);
            turn.Tick(0.5f);

            var yaw = turn.VisualYaw(clipOwnsTurn: false);
            Assert.That(Mathf.DeltaAngle(yaw, 0f), Is.EqualTo(0f).Within(1f));
            Assert.That(turn.VisualYaw(clipOwnsTurn: true), Is.EqualTo(CharacterAnimationPose.VisualYaw(1)));
        }

        [Test]
        public void YawDelta_KeepsTurnRotationOnThePlayPlane()
        {
            var delta = Quaternion.Euler(12f, 90f, -8f);
            Assert.That(CharacterAnimationPose.YawDelta(delta), Is.EqualTo(90f).Within(0.5f));

            var locked = CharacterAnimationPose.PlayPlaneRotation(-90f);
            Assert.That(Mathf.DeltaAngle(locked.eulerAngles.y, -90f), Is.EqualTo(0f).Within(0.1f));
            Assert.That(Mathf.DeltaAngle(locked.eulerAngles.x, 0f), Is.EqualTo(0f).Within(0.1f));
            Assert.That(Mathf.DeltaAngle(locked.eulerAngles.z, 0f), Is.EqualTo(0f).Within(0.1f));
        }

        [Test]
        public void ReturningToCurrentFacing_CancelsTheTurn()
        {
            var turn = new CharacterTurnaround { Duration = 1.5f };
            turn.Request(-1);
            turn.Tick(0.4f);
            turn.Request(1);

            Assert.That(turn.IsTurning, Is.False);
            Assert.That(turn.FacingSign, Is.EqualTo(1));
        }
    }
}

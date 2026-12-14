using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class BowAimPoseTests
    {
        [Test]
        public void Weights_RaiseThenDrawThenLooseAlongTheShot()
        {
            BowAimPose.Weights(0.1f, 0.2f, 0f, 0.5f, 0f, 0.35f, false, false, false, out var pose, out var pull);
            Assert.That(pose, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(pull, Is.EqualTo(0f));

            BowAimPose.Weights(0.2f, 0.2f, 0.25f, 0.5f, 0f, 0.35f, true, false, true, out pose, out pull);
            Assert.That(pose, Is.EqualTo(1f));
            Assert.That(pull, Is.EqualTo(0.5f).Within(0.001f));

            BowAimPose.Weights(0f, 0.2f, 0f, 0.5f, 0f, 0.35f, false, false, true, out pose, out pull);
            Assert.That(pose, Is.EqualTo(1f));
            Assert.That(pull, Is.EqualTo(0f));

            BowAimPose.Weights(0f, 0.2f, 0f, 0.5f, 0.35f, 0.35f, false, true, true, out pose, out pull);
            Assert.That(pose, Is.EqualTo(1f));
            Assert.That(pull, Is.EqualTo(1f).Within(0.001f));

            BowAimPose.Weights(0f, 0.2f, 0f, 0.5f, 0f, 0.35f, false, true, true, out pose, out pull);
            Assert.That(pose, Is.EqualTo(0f));
            Assert.That(pull, Is.EqualTo(0f));
        }

        [Test]
        public void Targets_ReachAlongTheShotAndPullBackToTheCheek()
        {
            var bowShoulder = new Vector3(0f, 1.4f, 0f);
            var drawShoulder = new Vector3(-0.3f, 1.4f, 0f);
            BowAimPose.Targets(bowShoulder, drawShoulder, 0.6f, 1, 0f, out var bowHand, out var drawHand);
            Assert.That(bowHand.x, Is.GreaterThan(bowShoulder.x));
            Assert.That(Mathf.Abs(bowHand.z - bowShoulder.z), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(drawHand.x, Is.LessThan(bowHand.x));

            BowAimPose.Targets(bowShoulder, drawShoulder, 0.6f, 1, 1f, out _, out var fullDraw);
            Assert.That(fullDraw.x, Is.LessThan(drawHand.x));
            Assert.That(Vector3.Distance(fullDraw, drawShoulder), Is.LessThan(Vector3.Distance(drawHand, drawShoulder)));
        }

        [Test]
        public void TwoBone_PutsTheHandOnTheTarget()
        {
            var shoulder = new GameObject("Shoulder");
            var elbow = new GameObject("Elbow");
            var hand = new GameObject("Hand");
            elbow.transform.SetParent(shoulder.transform, false);
            hand.transform.SetParent(elbow.transform, false);
            elbow.transform.localPosition = Vector3.up;
            hand.transform.localPosition = Vector3.up;

            var target = new Vector3(1.2f, 0.2f, 0f);
            TwoBoneIk.Solve(shoulder.transform, elbow.transform, hand.transform, target, target - Vector3.up);

            Assert.That(Vector3.Distance(hand.transform.position, target), Is.LessThan(0.02f));
            Object.DestroyImmediate(shoulder);
        }
    }
}

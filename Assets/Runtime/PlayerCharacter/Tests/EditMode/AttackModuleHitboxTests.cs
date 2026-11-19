using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;
using UnityEngine.TestTools.Utils;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class AttackModuleHitboxTests
    {
        private static readonly Vector3EqualityComparer Comparer = new(0.0001f);

        [Test]
        public void GetHitboxWorldCenter_AppliesHeightAndForwardOffsetsForPositiveFacing()
        {
            var center = AttackModule.GetHitboxWorldCenter(
                new Vector3(2f, 3f, 4f),
                facingSign: 1f,
                heightOffset: 1f,
                forwardOffset: 0.9f);

            Assert.That(center, Is.EqualTo(new Vector3(2.9f, 4f, 4f)).Using(Comparer));
        }

        [Test]
        public void GetHitboxWorldCenter_FlipsForwardOffsetForNegativeFacing()
        {
            var center = AttackModule.GetHitboxWorldCenter(
                new Vector3(2f, 3f, 4f),
                facingSign: -1f,
                heightOffset: 1f,
                forwardOffset: 0.9f);

            Assert.That(center, Is.EqualTo(new Vector3(1.1f, 4f, 4f)).Using(Comparer));
        }

        [Test]
        public void GetHitboxWorldCenter_TreatsZeroFacingAsPositive()
        {
            var center = AttackModule.GetHitboxWorldCenter(
                Vector3.zero,
                facingSign: 0f,
                heightOffset: 1f,
                forwardOffset: 0.9f);

            Assert.That(center, Is.EqualTo(new Vector3(0.9f, 1f, 0f)).Using(Comparer));
        }
    }
}

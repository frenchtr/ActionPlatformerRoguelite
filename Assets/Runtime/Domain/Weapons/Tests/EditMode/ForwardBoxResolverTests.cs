using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using UnityEngine;
using UnityEngine.TestTools.Utils;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapons
{
    public class ForwardBoxResolverTests
    {
        private static readonly Vector3EqualityComparer Comparer = new(0.0001f);

        [Test]
        public void ResolveHitVolume_StartsAtOriginAndKeepsAuthoredForwardEdge()
        {
            var volume = ForwardBoxResolver.ResolveHitVolume(
                new Vector3(2f, 3f, 4f),
                facingSign: 1f,
                heightOffset: 1f,
                hitboxSize: new Vector3(2f, 1.6f, 1.5f),
                forwardOffset: 1.3f);

            Assert.That(volume.Center, Is.EqualTo(new Vector3(3.15f, 4f, 4f)).Using(Comparer));
            Assert.That(volume.Size, Is.EqualTo(new Vector3(2.3f, 1.6f, 1.5f)).Using(Comparer));
        }

        [Test]
        public void ResolveHitVolume_MirrorsAcrossOriginWhenFacingLeft()
        {
            var volume = ForwardBoxResolver.ResolveHitVolume(
                new Vector3(2f, 3f, 4f),
                facingSign: -1f,
                heightOffset: 1f,
                hitboxSize: new Vector3(2f, 1.6f, 1.5f),
                forwardOffset: 1.3f);

            Assert.That(volume.Center, Is.EqualTo(new Vector3(0.85f, 4f, 4f)).Using(Comparer));
            Assert.That(volume.Size, Is.EqualTo(new Vector3(2.3f, 1.6f, 1.5f)).Using(Comparer));
        }

        [Test]
        public void ResolveHitVolume_TreatsZeroFacingAsPositive()
        {
            var volume = ForwardBoxResolver.ResolveHitVolume(
                Vector3.zero,
                facingSign: 0f,
                heightOffset: 1f,
                hitboxSize: new Vector3(2f, 1.6f, 1.5f),
                forwardOffset: 1.3f);

            Assert.That(volume.Center, Is.EqualTo(new Vector3(1.15f, 1f, 0f)).Using(Comparer));
        }

        [Test]
        public void ResolveHitVolume_DropsCoverageBehindTheOrigin()
        {
            var volume = ForwardBoxResolver.ResolveHitVolume(
                Vector3.zero,
                facingSign: 1f,
                heightOffset: 1f,
                hitboxSize: new Vector3(2f, 1.4f, 1f),
                forwardOffset: 0.4f);

            Assert.That(volume.Center, Is.EqualTo(new Vector3(0.7f, 1f, 0f)).Using(Comparer));
            Assert.That(volume.Size, Is.EqualTo(new Vector3(1.4f, 1.4f, 1f)).Using(Comparer));
        }

        [Test]
        public void ResolveHitVolume_ExtraForwardReachDoesNotReopenTheGap()
        {
            var volume = ForwardBoxResolver.ResolveHitVolume(
                Vector3.zero,
                facingSign: 1f,
                heightOffset: 1f,
                hitboxSize: new Vector3(2f, 1.6f, 1.5f),
                forwardOffset: 2f);

            Assert.That(volume.Center, Is.EqualTo(new Vector3(1.5f, 1f, 0f)).Using(Comparer));
            Assert.That(volume.Size.x, Is.EqualTo(3f).Within(0.0001f));
        }
    }
}

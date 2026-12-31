using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class ChargeTelegraphLayoutTests
    {
        private static readonly Vector3 Body = new(4f, 0f, 0f);
        private static readonly Vector3 Hitbox = new(2.2f, 1.8f, 1.2f);
        private static readonly Vector3 Offset = new(0f, 1f, 0f);
        private const float LaneLength = 14f;

        [Test]
        public void FillingVolume_IsTheBody_NotTheLane()
        {
            ChargeTelegraphLayout.FillingVolume(Body, Hitbox, Offset, out var center, out var size);

            Assert.That(size, Is.EqualTo(Hitbox));
            Assert.That(size.x, Is.Not.EqualTo(LaneLength));
            Assert.That(center, Is.EqualTo(Body + Offset));
        }

        [Test]
        public void LanePreview_CoversThePath_WithoutUsingTheBodySize()
        {
            ChargeTelegraphLayout.LanePreview(Body, 1, LaneLength, Hitbox, Offset, out var rightCenter, out var rightSize);
            ChargeTelegraphLayout.LanePreview(Body, -1, LaneLength, Hitbox, Offset, out var leftCenter, out var leftSize);

            Assert.That(rightSize, Is.EqualTo(new Vector3(LaneLength, Hitbox.y, Hitbox.z)));
            Assert.That(rightCenter.x, Is.EqualTo(Body.x + (LaneLength * 0.5f)).Within(0.0001f));
            Assert.That(leftSize, Is.EqualTo(rightSize));
            Assert.That(leftCenter.x, Is.EqualTo(Body.x - (LaneLength * 0.5f)).Within(0.0001f));
            Assert.That(rightSize.x, Is.GreaterThan(Hitbox.x));
        }
    }
}

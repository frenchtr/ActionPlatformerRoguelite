using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.FloatingText;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.FloatingText
{
    public class FloatingTextProjectionTests
    {
        [Test]
        public void HeadWorldPoint_UsesCapsuleTopAboveTheFeet()
        {
            var body = new GameObject(nameof(HeadWorldPoint_UsesCapsuleTopAboveTheFeet));
            body.transform.position = new Vector3(3f, 0f, 1f);
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1f, 0f);
            capsule.height = 2f;

            var placed = FloatingTextProjection.TryHeadWorldPoint(
                body.transform,
                capsule,
                FloatingTextProjection.DefaultHeadClearance,
                out var world);

            Assert.That(placed, Is.True);
            Assert.That(world.x, Is.EqualTo(3f).Within(0.001f));
            Assert.That(world.y, Is.EqualTo(2.25f).Within(0.001f));
            Assert.That(world.z, Is.EqualTo(1f).Within(0.001f));
            Assert.That(world.y, Is.Not.EqualTo(body.transform.position.y));
            Object.DestroyImmediate(body);
        }

        [Test]
        public void HeadWorldPoint_ShortEnemy_SitsOnThatCapsule()
        {
            var body = new GameObject(nameof(HeadWorldPoint_ShortEnemy_SitsOnThatCapsule));
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.7f, 0f);
            capsule.height = 1.4f;

            FloatingTextProjection.TryHeadWorldPoint(
                body.transform,
                capsule,
                0.25f,
                out var world);

            Assert.That(world.y, Is.EqualTo(1.65f).Within(0.001f));
            Object.DestroyImmediate(body);
        }

        [Test]
        public void HeadWorldPoint_WithoutCapsule_Fails()
        {
            var body = new GameObject(nameof(HeadWorldPoint_WithoutCapsule_Fails));

            var placed = FloatingTextProjection.TryHeadWorldPoint(
                body.transform,
                null,
                0.25f,
                out _);

            Assert.That(placed, Is.False);
            Object.DestroyImmediate(body);
        }

        [Test]
        public void ScreenToCanvasCenter_MapsTheScreenCenterToTheCanvasCenter()
        {
            var canvas = FloatingTextProjection.ScreenToCanvasCenter(
                new Vector3(960f, 540f, 0f),
                new Vector2(1920f, 1080f),
                new Vector2(1920f, 1080f));

            Assert.That(canvas.x, Is.EqualTo(0f).Within(0.001f));
            Assert.That(canvas.y, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void ScreenToCanvasCenter_MapsTheScreenOriginToTheCanvasCorner()
        {
            var canvas = FloatingTextProjection.ScreenToCanvasCenter(
                Vector3.zero,
                new Vector2(1920f, 1080f),
                new Vector2(1920f, 1080f));

            Assert.That(canvas.x, Is.EqualTo(-960f).Within(0.001f));
            Assert.That(canvas.y, Is.EqualTo(-540f).Within(0.001f));
        }

        [Test]
        public void IsOnScreen_RejectsBehindAndOutsideTheViewport()
        {
            Assert.That(FloatingTextProjection.IsOnScreen(new Vector3(0.5f, 0.5f, 1f)), Is.True);
            Assert.That(FloatingTextProjection.IsOnScreen(new Vector3(0.5f, 0.5f, -0.1f)), Is.False);
            Assert.That(FloatingTextProjection.IsOnScreen(new Vector3(1.2f, 0.5f, 1f)), Is.False);
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RemainingEnemyIndicator;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class RemainingEnemyIndicatorPresenterTests
    {
        private static readonly Vector2 CanvasSize = new(200f, 100f);
        private const float Padding = 24f;

        [Test]
        public void Present_NonCombatRoom_Hides()
        {
            var view = new FakeView();
            var presenter = new RemainingEnemyIndicatorPresenter(view);

            presenter.Present(false, Vector2.zero, new[] { OffRight(new Vector2(8f, 0f)) }, CanvasSize, Padding);

            Assert.AreEqual(1, view.HideCount);
            Assert.AreEqual(0, view.ShowCount);
        }

        [Test]
        public void Present_NoLivingEnemies_Hides()
        {
            var view = new FakeView();
            var presenter = new RemainingEnemyIndicatorPresenter(view);

            presenter.Present(true, Vector2.zero, new List<EnemySighting>(), CanvasSize, Padding);

            Assert.AreEqual(1, view.HideCount);
            Assert.AreEqual(0, view.ShowCount);
        }

        [Test]
        public void Present_AnyEnemyOnScreen_HidesEvenIfAnotherIsOutside()
        {
            var view = new FakeView();
            var presenter = new RemainingEnemyIndicatorPresenter(view);
            var living = new[]
            {
                OffRight(new Vector2(40f, 0f)),
                new EnemySighting(new Vector2(2f, 0f), new Vector3(0.4f, 0.5f, 6f), new Vector2(-20f, 0f)),
            };

            presenter.Present(true, Vector2.zero, living, CanvasSize, Padding);

            Assert.AreEqual(1, view.HideCount);
            Assert.AreEqual(0, view.ShowCount);
        }

        [Test]
        public void Present_AllOutside_ShowsCountAndAimsAtTheNearest()
        {
            var view = new FakeView();
            var presenter = new RemainingEnemyIndicatorPresenter(view);
            var living = new[]
            {
                new EnemySighting(new Vector2(30f, -20f), new Vector3(0.4f, -0.2f, 8f), new Vector2(-10f, -300f)),
                new EnemySighting(new Vector2(4f, 1f), new Vector3(1.2f, 0.55f, 8f), new Vector2(250f, 10f)),
            };

            presenter.Present(true, Vector2.zero, living, CanvasSize, Padding);

            Assert.AreEqual(0, view.HideCount);
            Assert.AreEqual(1, view.ShowCount);
            Assert.AreEqual(2, view.Count);
            Assert.AreEqual(76f, view.AnchoredPosition.x, 0.001f);
            Assert.AreEqual(3.04f, view.AnchoredPosition.y, 0.001f);
            Assert.AreEqual(-Mathf.Atan2(250f, 10f) * Mathf.Rad2Deg, view.RotationZ, 0.001f);
        }

        [Test]
        public void Present_BehindCamera_StaysOffScreenAndFlipsTheDirection()
        {
            var view = new FakeView();
            var presenter = new RemainingEnemyIndicatorPresenter(view);
            var behind = new EnemySighting(
                new Vector2(12f, 0f),
                new Vector3(0.1f, 0.5f, -2f),
                new Vector2(-400f, 0f));

            presenter.Present(true, Vector2.zero, new[] { behind }, CanvasSize, Padding);

            Assert.AreEqual(0, view.HideCount);
            Assert.AreEqual(1, view.ShowCount);
            Assert.AreEqual(1, view.Count);
            Assert.AreEqual(76f, view.AnchoredPosition.x, 0.001f);
            Assert.AreEqual(0f, view.AnchoredPosition.y, 0.001f);
            Assert.AreEqual(-90f, view.RotationZ, 0.001f);
        }

        private static EnemySighting OffRight(Vector2 planar)
        {
            return new EnemySighting(planar, new Vector3(1.5f, 0.5f, 5f), new Vector2(400f, 0f));
        }

        private sealed class FakeView : IRemainingEnemyIndicatorView
        {
            public int HideCount { get; private set; }

            public int ShowCount { get; private set; }

            public Vector2 AnchoredPosition { get; private set; }

            public float RotationZ { get; private set; }

            public int Count { get; private set; }

            public void Hide()
            {
                this.HideCount++;
            }

            public void Show(Vector2 anchoredPosition, float rotationZ, int count)
            {
                this.ShowCount++;
                this.AnchoredPosition = anchoredPosition;
                this.RotationZ = rotationZ;
                this.Count = count;
            }
        }
    }
}

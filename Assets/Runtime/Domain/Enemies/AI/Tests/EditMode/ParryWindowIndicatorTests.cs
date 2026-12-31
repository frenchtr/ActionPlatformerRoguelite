using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class ParryWindowIndicatorTests
    {
        private GameObject go;
        private ParryWindowIndicator indicator;

        [SetUp]
        public void SetUp()
        {
            this.go = new GameObject("ParryWindowIndicatorHost");
            this.go.SetActive(false);
            this.indicator = this.go.AddComponent<ParryWindowIndicator>();
            this.go.SetActive(true);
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
        public void Show_AtWindowOpen_IsFullAndVisible()
        {
            this.indicator.Show(remaining: 0.35f, windowDuration: 0.35f);

            Assert.That(this.indicator.IsShown, Is.True);
            Assert.That(this.indicator.Progress01, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void Show_NearWindowEnd_ShrinksTowardClosed()
        {
            this.indicator.Show(remaining: 0.05f, windowDuration: 0.35f);

            Assert.That(this.indicator.IsShown, Is.True);
            Assert.That(this.indicator.Progress01, Is.GreaterThan(0.8f));
        }

        [Test]
        public void Hide_ClearsShownState()
        {
            this.indicator.Show(0.2f, 0.35f);
            this.indicator.Hide();

            Assert.That(this.indicator.IsShown, Is.False);
            Assert.That(this.indicator.Progress01, Is.EqualTo(0f));
        }
    }
}

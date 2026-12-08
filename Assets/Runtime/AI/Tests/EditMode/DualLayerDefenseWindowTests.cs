using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class DualLayerDefenseWindowTests
    {
        private static readonly Color Family = new(1f, 0.2f, 0.1f, 1f);
        private static readonly Vector3 Center = new(1f, 0.5f, 0f);
        private static readonly Vector3 Zone = new(4f, 1.2f, 1f);

        private GameObject host;
        private AimBoxAttackIndicator indicator;

        [SetUp]
        public void SetUp()
        {
            this.host = new GameObject("DefenseWindowHost");
            this.indicator = new AimBoxAttackIndicator(this.host.transform, AttackIndicatorPresentationSettings.Default);
        }

        [TearDown]
        public void TearDown()
        {
            this.indicator?.Dispose();
            if (this.host != null)
            {
                Object.DestroyImmediate(this.host);
            }
        }

        [Test]
        public void OpeningTheWindow_RecolorsOnlyTheInnerFill()
        {
            this.indicator.Show(Center, Zone, Family, 0.5f, AttackIndicatorOrigin.Left, 0.2f);
            this.indicator.SetProgress(0.2f);

            Assert.That(this.indicator.HasWindupPiece, Is.True);
            Assert.That(this.indicator.HasWindowPiece, Is.True);
            AssertRgb(this.indicator.OuterColor, Family);
            AssertRgb(this.indicator.InnerColor, Family);
            AssertRgb(this.indicator.WindupColor, Family);
            AssertRgb(this.indicator.WindowPieceColor, DefenseWindowMark.WindowColor);
            Assert.That(this.indicator.OuterColor.a, Is.EqualTo(AttackIndicatorPresentationSettings.Default.OuterAlpha).Within(0.0001f));

            this.indicator.SetProgress(DefenseWindowMark.WindowStart(0.5f, 0.2f));

            Assert.That(this.indicator.HasWindupPiece, Is.False);
            Assert.That(this.indicator.HasWindowPiece, Is.True);
            AssertRgb(this.indicator.OuterColor, Family);
            AssertRgb(this.indicator.InnerColor, DefenseWindowMark.WindowColor);
            AssertRgb(this.indicator.WindowPieceColor, DefenseWindowMark.WindowColor);
            Assert.That(this.indicator.InnerColor.a, Is.EqualTo(AttackIndicatorPresentationSettings.Default.InnerAlpha).Within(0.0001f));
        }

        [Test]
        public void WindowThatCoversTheTelegraph_IsAFullCoolWhiteStripe_AndTheInnerFillStartsThere()
        {
            this.indicator.Show(Center, Zone, Family, 0.2f, AttackIndicatorOrigin.Center, 0.2f);

            Assert.That(this.indicator.Progress, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(this.indicator.HasWindupPiece, Is.False);
            Assert.That(this.indicator.HasWindowPiece, Is.True);
            Assert.That(this.indicator.WindowWorldSize.x, Is.EqualTo(Zone.x).Within(0.001f));
            AssertRgb(this.indicator.InnerColor, DefenseWindowMark.WindowColor);
            AssertRgb(this.indicator.WindowPieceColor, DefenseWindowMark.WindowColor);
            AssertRgb(this.indicator.OuterColor, Family);
        }

        [Test]
        public void WindowOfZero_BuildsNoBand()
        {
            this.indicator.Show(Center, Zone, Family, 0.55f, AttackIndicatorOrigin.Center, 0f);

            Assert.That(this.indicator.HasDefenseBand, Is.False);
            Assert.That(this.indicator.HasWindupPiece, Is.False);
            Assert.That(this.indicator.HasWindowPiece, Is.False);
            Assert.That(this.indicator.InnerIsVisible, Is.True);
            AssertRgb(this.indicator.InnerColor, Family);
        }

        [Test]
        public void ShowOuterPreview_HasNoBand()
        {
            this.indicator.Show(Center, Zone, Family, 0.55f, AttackIndicatorOrigin.Left, 0.35f);
            Assert.That(this.indicator.HasDefenseBand, Is.True);

            this.indicator.ShowOuterPreview(Center, Zone, Family);

            Assert.That(this.indicator.IsOuterPreview, Is.True);
            Assert.That(this.indicator.HasDefenseBand, Is.False);
            Assert.That(this.indicator.InnerIsVisible, Is.False);
            AssertRgb(this.indicator.OuterColor, Family);
        }

        [Test]
        public void LeftAndCenterOrigins_ShareTheSameTopBand()
        {
            var centerIndicator = new AimBoxAttackIndicator(this.host.transform, AttackIndicatorPresentationSettings.Default);
            try
            {
                this.indicator.Show(Center, Zone, Family, 0.55f, AttackIndicatorOrigin.Left, 0.35f);
                centerIndicator.Show(Center, Zone, Family, 0.55f, AttackIndicatorOrigin.Center, 0.35f);
                var progress = DefenseWindowMark.WindowStart(0.55f, 0.35f) * 0.5f;
                this.indicator.SetProgress(progress);
                centerIndicator.SetProgress(progress);

                AssertClose(this.indicator.WindupWorldCenter, centerIndicator.WindupWorldCenter);
                AssertClose(this.indicator.WindowWorldCenter, centerIndicator.WindowWorldCenter);
                Assert.That(this.indicator.WindupWorldSize.x, Is.EqualTo(centerIndicator.WindupWorldSize.x).Within(0.001f));
                Assert.That(this.indicator.WindowWorldSize.x, Is.EqualTo(centerIndicator.WindowWorldSize.x).Within(0.001f));
            }
            finally
            {
                centerIndicator.Dispose();
            }
        }

        [Test]
        public void TallZone_KeepsAFixedWorldStripeThickness()
        {
            var tall = new AimBoxAttackIndicator(this.host.transform, AttackIndicatorPresentationSettings.Default);
            try
            {
                this.indicator.Show(Center, new Vector3(4f, 1f, 1f), Family, 0.55f, AttackIndicatorOrigin.Center, 0.35f);
                tall.Show(Center, new Vector3(4f, 6f, 1f), Family, 0.55f, AttackIndicatorOrigin.Center, 0.35f);

                Assert.That(this.indicator.StripeWorldHeight, Is.EqualTo(DefenseWindowMark.DefaultStripeThickness).Within(0.001f));
                Assert.That(tall.StripeWorldHeight, Is.EqualTo(this.indicator.StripeWorldHeight).Within(0.001f));
            }
            finally
            {
                tall.Dispose();
            }
        }

        [Test]
        public void MoveTo_CarriesTheTopBand()
        {
            this.indicator.Show(Center, Zone, Family, 0.55f, AttackIndicatorOrigin.Center, 0.35f);
            var before = this.indicator.WindowWorldCenter;

            this.indicator.MoveTo(Center + new Vector3(3f, -1f, 0.25f));

            Assert.That(this.indicator.WindowWorldCenter.x, Is.EqualTo(before.x + 3f).Within(0.001f));
            Assert.That(this.indicator.WindowWorldCenter.y, Is.EqualTo(before.y - 1f).Within(0.001f));
            Assert.That(this.indicator.HasDefenseBand, Is.True);
        }

        [Test]
        public void LayoutRefresh_DoesNotRestartProgress()
        {
            this.indicator.Show(Center, Zone, Family, 0.55f, AttackIndicatorOrigin.Left, 0.35f);
            this.indicator.SetProgress(0.25f);

            this.indicator.Show(Center + Vector3.right, Zone, Family, 0.55f, AttackIndicatorOrigin.Left, 0.35f);

            Assert.That(this.indicator.Progress, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(this.indicator.HasWindupPiece, Is.True);
        }

        private static void AssertRgb(Color actual, Color expected)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(0.001f));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(0.001f));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(0.001f));
        }

        private static void AssertClose(Vector3 actual, Vector3 expected)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(0.001f));
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(0.001f));
        }
    }
}

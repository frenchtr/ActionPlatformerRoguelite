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
        private AimShapeAttackIndicator indicator;

        [SetUp]
        public void SetUp()
        {
            this.host = new GameObject("DefenseWindowHost");
            this.indicator = new AimShapeAttackIndicator(
                this.host.transform,
                AttackIndicatorPresentationSettings.Default,
                AimTelegraphShape.Cone);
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
        public void Slash_IsAConeAimedAcrossTheZone()
        {
            this.indicator.Show(Center, Zone, Family, 0.5f, AttackIndicatorOrigin.Left, 0.2f);

            Assert.That(this.indicator.Shape, Is.EqualTo(AimTelegraphShape.Cone));
            Assert.That(this.indicator.AimDirection.x, Is.GreaterThan(0.9f));
            Assert.That(this.indicator.WorldPosition.x, Is.LessThan(Center.x));
            Assert.That(this.indicator.Range, Is.EqualTo(Zone.x + 1f).Within(0.001f));
            Assert.That(this.indicator.FieldOfView, Is.GreaterThan(12f));
        }

        [Test]
        public void OpeningTheWindow_RecolorsOnlyTheFill()
        {
            this.indicator.Show(Center, Zone, Family, 0.5f, AttackIndicatorOrigin.Left, 0.2f);
            this.indicator.SetProgress(0.2f);

            AssertRgb(this.indicator.MainColor, Family);
            AssertRgb(this.indicator.FillColor, Family);
            Assert.That(this.indicator.FillAmount, Is.EqualTo(0.2f).Within(0.0001f));

            this.indicator.SetProgress(DefenseWindowMark.WindowStart(0.5f, 0.2f));

            AssertRgb(this.indicator.MainColor, Family);
            AssertRgb(this.indicator.FillColor, DefenseWindowMark.WindowColor);
            Assert.That(this.indicator.FillAmount, Is.EqualTo(0.6f).Within(0.0001f));
        }

        [Test]
        public void WindowThatCoversTheTelegraph_StartsTheFillCoolWhite()
        {
            this.indicator.Show(Center, Zone, Family, 0.2f, AttackIndicatorOrigin.Center, 0.2f);

            Assert.That(this.indicator.Progress, Is.EqualTo(0f).Within(0.0001f));
            AssertRgb(this.indicator.MainColor, Family);
            AssertRgb(this.indicator.FillColor, DefenseWindowMark.WindowColor);
        }

        [Test]
        public void WindowOfZero_KeepsTheFamilyFill()
        {
            this.indicator.Show(Center, Zone, Family, 0.55f, AttackIndicatorOrigin.Center, 0f);
            this.indicator.SetProgress(0.5f);

            AssertRgb(this.indicator.FillColor, Family);
            Assert.That(this.indicator.FillAmount, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void OuterPreview_ShowsTheShapeWithNoFill()
        {
            this.indicator.Show(Center, Zone, Family, 0.5f, AttackIndicatorOrigin.Left, 0.2f);
            this.indicator.SetProgress(0.8f);
            this.indicator.ShowOuterPreview(Center, Zone, Family);

            Assert.That(this.indicator.IsOuterPreview, Is.True);
            Assert.That(this.indicator.IsShowing, Is.True);
            Assert.That(this.indicator.FillAmount, Is.EqualTo(0f).Within(0.0001f));
            AssertRgb(this.indicator.FillColor, Family);
            AssertRgb(this.indicator.MainColor, Family);
        }

        [Test]
        public void Line_RunsTheLengthAndWidthOfTheZone()
        {
            this.indicator.Dispose();
            this.indicator = new AimShapeAttackIndicator(
                this.host.transform,
                AttackIndicatorPresentationSettings.Default,
                AimTelegraphShape.Line);
            this.indicator.Show(Center, Zone, Family, 0.5f, AttackIndicatorOrigin.Left, 0f);

            Assert.That(this.indicator.Shape, Is.EqualTo(AimTelegraphShape.Line));
            Assert.That(this.indicator.AimDirection.x, Is.GreaterThan(0.9f));
            Assert.That(this.indicator.Forward.z, Is.GreaterThan(0.9f));
            Assert.That(this.indicator.Range, Is.EqualTo(Zone.x).Within(0.001f));
            Assert.That(this.indicator.Width, Is.EqualTo(Zone.y).Within(0.001f));
            Assert.That(this.indicator.WorldPosition.x, Is.EqualTo(Center.x - Zone.x * 0.5f).Within(0.001f));
        }

        [Test]
        public void ChargeLine_LiesParallelToTheGroundFacingWorldUp()
        {
            this.indicator.Dispose();
            this.indicator = new AimShapeAttackIndicator(
                this.host.transform,
                AttackIndicatorPresentationSettings.Default,
                AimTelegraphShape.Line,
                alignToGround: true);
            this.indicator.Show(Center, Zone, Family, 0.5f, AttackIndicatorOrigin.Left, 0f);

            Assert.That(this.indicator.Forward.y, Is.GreaterThan(0.9f));
            Assert.That(this.indicator.AimDirection.x, Is.GreaterThan(0.9f));
            Assert.That(this.indicator.Range, Is.EqualTo(Zone.x).Within(0.001f));
            Assert.That(this.indicator.Width, Is.EqualTo(Zone.y).Within(0.001f));
            Assert.That(this.indicator.WorldPosition.y, Is.EqualTo(Center.y).Within(0.001f));
        }

        [Test]
        public void Target_SitsOnTheZoneAtItsWidestSize()
        {
            this.indicator.Dispose();
            this.indicator = new AimShapeAttackIndicator(
                this.host.transform,
                AttackIndicatorPresentationSettings.Default,
                AimTelegraphShape.Target);
            this.indicator.Show(Center, Zone, Family, 0.5f, AttackIndicatorOrigin.Center, 0.2f);

            Assert.That(this.indicator.Shape, Is.EqualTo(AimTelegraphShape.Target));
            Assert.That(this.indicator.WorldPosition.x, Is.EqualTo(Center.x).Within(0.001f));
            Assert.That(this.indicator.WorldPosition.y, Is.EqualTo(Center.y).Within(0.001f));
            Assert.That(this.indicator.RadialSize, Is.EqualTo(Zone.x).Within(0.001f));
        }

        [Test]
        public void LeftAndCenterOrigins_UseTheSameWindowColorOnDifferentShapes()
        {
            this.indicator.Show(Center, Zone, Family, 0.55f, AttackIndicatorOrigin.Left, 0.35f);
            this.indicator.SetProgress(1f);
            var leftFill = this.indicator.FillColor;

            var centerIndicator = new AimShapeAttackIndicator(
                this.host.transform,
                AttackIndicatorPresentationSettings.Default,
                AimTelegraphShape.Target);
            try
            {
                centerIndicator.Show(Center, Zone, Family, 0.55f, AttackIndicatorOrigin.Center, 0.35f);
                centerIndicator.SetProgress(1f);

                Assert.That(this.indicator.Shape, Is.EqualTo(AimTelegraphShape.Cone));
                Assert.That(centerIndicator.Shape, Is.EqualTo(AimTelegraphShape.Target));
                AssertRgb(leftFill, DefenseWindowMark.WindowColor);
                AssertRgb(centerIndicator.FillColor, DefenseWindowMark.WindowColor);
            }
            finally
            {
                centerIndicator.Dispose();
            }
        }

        [Test]
        public void MoveTo_CarriesATarget()
        {
            this.indicator.Dispose();
            this.indicator = new AimShapeAttackIndicator(
                this.host.transform,
                AttackIndicatorPresentationSettings.Default,
                AimTelegraphShape.Target);
            this.indicator.Show(Center, Zone, Family, 0.5f, AttackIndicatorOrigin.Center, 0.2f);
            this.indicator.MoveTo(new Vector3(6f, 2f, 0f));

            Assert.That(this.indicator.WorldPosition.x, Is.EqualTo(6f).Within(0.001f));
            Assert.That(this.indicator.WorldPosition.y, Is.EqualTo(2f).Within(0.001f));
        }

        [Test]
        public void Parabolic_StartsAtTheAttackerAndLandsOnTheZone()
        {
            var body = new GameObject("LeapBody");
            this.host.transform.SetParent(body.transform, false);
            this.indicator.Dispose();
            this.indicator = new AimShapeAttackIndicator(
                this.host.transform,
                AttackIndicatorPresentationSettings.Default,
                AimTelegraphShape.Parabolic);
            try
            {
                body.transform.position = new Vector3(0f, 0f, 0f);
                this.indicator.Show(new Vector3(5f, 0.2f, 0f), Zone, Family, 0.9f, AttackIndicatorOrigin.Center, 0.35f);

                Assert.That(this.indicator.Shape, Is.EqualTo(AimTelegraphShape.Parabolic));
                Assert.That(this.indicator.WorldPosition.x, Is.EqualTo(0f).Within(0.001f));
                Assert.That(this.indicator.AimDirection.x, Is.GreaterThan(0.9f));
                Assert.That(this.indicator.Forward.y, Is.GreaterThan(0.9f));
                Assert.That(this.indicator.EndPoint.x, Is.EqualTo(5f).Within(0.05f));
                Assert.That(this.indicator.Range, Is.EqualTo(5f).Within(0.05f));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        [Test]
        public void LayoutRefresh_KeepsTheFillAmount()
        {
            this.indicator.Show(Center, Zone, Family, 0.8f, AttackIndicatorOrigin.Left, 0.2f);
            this.indicator.SetProgress(0.25f);
            this.indicator.Show(Center + Vector3.right, Zone, Family, 0.8f, AttackIndicatorOrigin.Left, 0.2f);

            Assert.That(this.indicator.Progress, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(this.indicator.FillAmount, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(this.indicator.WorldPosition.x, Is.LessThan(Center.x + 1f));
        }

        private static void AssertRgb(Color actual, Color expected)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(0.001f));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(0.001f));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(0.001f));
        }
    }
}

using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class DualLayerDefenseWindowTests
    {
        private GameObject host;
        private DualLayerBoxAttackIndicator indicator;
        private AttackIndicatorPresentationSettings settings;

        [SetUp]
        public void SetUp()
        {
            this.host = new GameObject("DefenseWindowIndicatorHost");
            this.settings = AttackIndicatorPresentationSettings.Default;
            this.settings.DefenseColorShiftDuration = 0f;
            this.indicator = new DualLayerBoxAttackIndicator(this.host.transform, null, this.settings);
        }

        [TearDown]
        public void TearDown()
        {
            this.indicator?.Hide();
            if (this.host != null)
            {
                Object.DestroyImmediate(this.host);
            }
        }

        [Test]
        public void Show_SplitsTheTopBandByClock_ForEveryOrigin()
        {
            var expected = DefenseWindowMark.Evaluate(
                0f,
                0.6f,
                this.settings.ResolvedDefenseBandThickness,
                1f);
            var origins = new[] { AttackIndicatorOrigin.Left, AttackIndicatorOrigin.Center };
            for (var i = 0; i < origins.Length; i++)
            {
                this.indicator.Hide();
                this.indicator.Show(
                    Vector3.zero,
                    Vector3.one,
                    Color.red,
                    telegraphDuration: 0.5f,
                    origins[i],
                    defenseWindowDuration: 0.2f);

                var windup = FindNamed(this.host.transform, "DefenseTimerWindup");
                var window = FindNamed(this.host.transform, "DefenseTimerWindow");
                Assert.That(windup.gameObject.activeSelf, Is.True);
                Assert.That(window.gameObject.activeSelf, Is.True);
                AssertSegment(windup, expected.Windup);
                AssertSegment(window, expected.Window);
            }
        }

        [Test]
        public void Show_TallZone_KeepsAFixedWorldThickness()
        {
            var size = new Vector3(4f, 2f, 1f);
            this.indicator.Show(
                Vector3.zero,
                size,
                Color.red,
                telegraphDuration: 0.5f,
                AttackIndicatorOrigin.Center,
                defenseWindowDuration: 0.2f);

            var window = FindNamed(this.host.transform, "DefenseTimerWindow");
            var outer = FindNamed(this.host.transform, "AttackIndicatorOuter");
            var worldThickness = window.localScale.y * outer.lossyScale.y;

            Assert.That(worldThickness, Is.EqualTo(this.settings.ResolvedDefenseBandThickness).Within(0.0001f));
            Assert.That(window.localPosition.y, Is.EqualTo(0.5f + (window.localScale.y * 0.5f)).Within(0.0001f));
        }

        [Test]
        public void Show_ZeroWindow_HasNoBand()
        {
            this.indicator.Show(
                Vector3.zero,
                Vector3.one,
                Color.red,
                telegraphDuration: 0.5f,
                AttackIndicatorOrigin.Center,
                defenseWindowDuration: 0f);

            Assert.That(FindNamed(this.host.transform, "DefenseTimerWindup"), Is.Null);
            Assert.That(FindNamed(this.host.transform, "DefenseTimerWindow"), Is.Null);
        }

        [Test]
        public void Show_WindowCoversTelegraph_StartsAsAFullDefenseStripe()
        {
            var family = new Color(1f, 0.2f, 0.1f, 1f);
            this.indicator.Show(
                Vector3.zero,
                Vector3.one,
                family,
                telegraphDuration: 0.2f,
                AttackIndicatorOrigin.Center,
                defenseWindowDuration: 0.35f);

            var defense = this.settings.ResolvedDefenseWindowColor;
            var windup = FindNamed(this.host.transform, "DefenseTimerWindup");
            var window = FindNamed(this.host.transform, "DefenseTimerWindow");
            Assert.That(windup.gameObject.activeSelf, Is.False);
            Assert.That(window.gameObject.activeSelf, Is.True);
            Assert.That(window.localScale.x, Is.EqualTo(1f).Within(0.0001f));
            AssertColor(ReadColor(window.GetComponent<Renderer>()), defense);
            AssertColor(ReadColor(FindRenderer(this.host.transform, "AttackIndicatorInner")), defense);
            AssertColor(
                ReadColor(FindRenderer(this.host.transform, "AttackIndicatorOuter")),
                WithAlpha(family, this.settings.OuterAlpha));
        }

        [Test]
        public void SetDefenseWindowOpen_RecolorsOnlyTheInnerFill()
        {
            var family = new Color(1f, 0.2f, 0.1f, 1f);
            this.indicator.Show(
                Vector3.zero,
                Vector3.one,
                family,
                telegraphDuration: 1f,
                AttackIndicatorOrigin.Center,
                defenseWindowDuration: 0.25f);

            this.indicator.SetDefenseWindowOpen(true);

            var defense = this.settings.ResolvedDefenseWindowColor;
            AssertColor(ReadColor(FindRenderer(this.host.transform, "AttackIndicatorInner")), defense);
            AssertColor(
                ReadColor(FindRenderer(this.host.transform, "AttackIndicatorOuter")),
                WithAlpha(family, this.settings.OuterAlpha));
            AssertColor(ReadColor(FindRenderer(this.host.transform, "DefenseTimerWindup")), WithAlpha(family, 1f));
            AssertColor(ReadColor(FindRenderer(this.host.transform, "DefenseTimerWindow")), defense);
        }

        [Test]
        public void ShowOuterPreview_HasNoBand()
        {
            this.indicator.Show(
                Vector3.zero,
                Vector3.one,
                Color.red,
                telegraphDuration: 0.5f,
                AttackIndicatorOrigin.Left,
                defenseWindowDuration: 0.2f);
            this.indicator.ShowOuterPreview(Vector3.zero, Vector3.one, Color.cyan);

            AssertInactive(FindNamed(this.host.transform, "DefenseTimerWindup"));
            AssertInactive(FindNamed(this.host.transform, "DefenseTimerWindow"));
            Assert.That(FindNamed(this.host.transform, "AttackIndicatorInner").gameObject.activeSelf, Is.False);
        }

        private static void AssertSegment(Transform actual, DefenseTimerSegment expected)
        {
            Assert.That(actual.localPosition.x, Is.EqualTo(expected.LocalPosition.x).Within(0.0001f));
            Assert.That(actual.localPosition.y, Is.EqualTo(expected.LocalPosition.y).Within(0.0001f));
            Assert.That(actual.localScale.x, Is.EqualTo(expected.LocalScale.x).Within(0.0001f));
            Assert.That(actual.localScale.y, Is.EqualTo(expected.LocalScale.y).Within(0.0001f));
        }

        private static void AssertInactive(Transform segment)
        {
            Assert.That(segment == null || !segment.gameObject.activeSelf, Is.True);
        }

        private static Transform FindNamed(Transform root, string name)
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name == name)
                {
                    return transforms[i];
                }
            }

            return null;
        }

        private static Renderer FindRenderer(Transform root, string name)
        {
            var transform = FindNamed(root, name);
            Assert.That(transform, Is.Not.Null, "Missing {0}.", name);
            return transform.GetComponent<Renderer>();
        }

        private static Color ReadColor(Renderer renderer)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            return block.GetColor("_BaseColor");
        }

        private static void AssertColor(Color actual, Color expected)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(0.001f));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(0.001f));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(0.001f));
            Assert.That(actual.a, Is.EqualTo(expected.a).Within(0.001f));
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}

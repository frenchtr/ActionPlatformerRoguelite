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
        public void Show_PlacesLeftGateOnEasedLeadingEdge()
        {
            this.indicator.Show(
                Vector3.zero,
                Vector3.one,
                Color.red,
                telegraphDuration: 0.5f,
                AttackIndicatorOrigin.Left,
                defenseWindowDuration: 0.2f);

            var gate = FindNamed(this.host.transform, "DefenseWindowGate");
            Assert.That(gate, Is.Not.Null);
            Assert.That(gate.gameObject.activeSelf, Is.True);

            var eased = DefenseWindowMark.EaseInCubic(0.6f);
            var edges = new DefenseGateEdge[4];
            DefenseWindowMark.EvaluateEdges(
                AttackIndicatorOrigin.Left,
                eased,
                this.settings.InnerStartScale,
                this.settings.DefenseGateThickness,
                edges);

            Assert.That(gate.localPosition.x, Is.EqualTo(edges[0].LocalPosition.x).Within(0.0001f));
            Assert.That(gate.localScale.x, Is.EqualTo(edges[0].LocalScale.x).Within(0.0001f));
        }

        [Test]
        public void Show_ZeroWindow_HasNoGate()
        {
            this.indicator.Show(
                Vector3.zero,
                Vector3.one,
                Color.red,
                telegraphDuration: 0.5f,
                AttackIndicatorOrigin.Center,
                defenseWindowDuration: 0f);

            Assert.That(FindNamed(this.host.transform, "DefenseWindowGate"), Is.Null);
        }

        [Test]
        public void Show_WindowCoversTelegraph_StartsInDefenseColor()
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
            AssertColor(ReadColor(FindRenderer(this.host.transform, "DefenseWindowGate")), defense);
        }

        [Test]
        public void ShowOuterPreview_HasNoGate()
        {
            this.indicator.Show(
                Vector3.zero,
                Vector3.one,
                Color.red,
                telegraphDuration: 0.5f,
                AttackIndicatorOrigin.Left,
                defenseWindowDuration: 0.2f);
            this.indicator.ShowOuterPreview(Vector3.zero, Vector3.one, Color.cyan);

            var gate = FindNamed(this.host.transform, "DefenseWindowGate");
            Assert.That(gate == null || !gate.gameObject.activeSelf, Is.True);
            Assert.That(FindNamed(this.host.transform, "AttackIndicatorInner").gameObject.activeSelf, Is.False);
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

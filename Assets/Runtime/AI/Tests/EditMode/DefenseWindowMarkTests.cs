using System;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class DefenseWindowMarkTests
    {
        [Test]
        public void LinearStart_LateSlice_IsClockFractionBeforeImpact()
        {
            var found = DefenseWindowMark.TryGetLinearStart(0.5f, 0.2f, out var start);

            Assert.That(found, Is.True);
            Assert.That(start, Is.EqualTo(0.6f).Within(0.0001f));
        }

        [Test]
        public void LinearStart_WindowCoversTelegraph_IsZero()
        {
            var found = DefenseWindowMark.TryGetLinearStart(0.2f, 0.35f, out var start);

            Assert.That(found, Is.True);
            Assert.That(start, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void LinearStart_ZeroWindow_IsOmitted()
        {
            var found = DefenseWindowMark.TryGetLinearStart(0.5f, 0f, out var start);

            Assert.That(found, Is.False);
            Assert.That(start, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void LeftGate_SitsOnLeadingEdgeAtEasedProgress()
        {
            const float startScale = 0.2f;
            const float thickness = 0.04f;
            var eased = DefenseWindowMark.EaseInCubic(0.6f);
            Span<DefenseGateEdge> edges = stackalloc DefenseGateEdge[4];
            var count = DefenseWindowMark.EvaluateEdges(
                AttackIndicatorOrigin.Left,
                eased,
                startScale,
                thickness,
                edges);

            AttackIndicatorGrowth.Evaluate(
                AttackIndicatorOrigin.Left,
                eased,
                startScale,
                out var scale,
                out var position);
            var leading = position.x + (scale.x * 0.5f);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(edges[0].LocalPosition.x, Is.EqualTo(leading).Within(0.0001f));
            Assert.That(edges[0].LocalScale.x, Is.EqualTo(thickness).Within(0.0001f));
            Assert.That(edges[0].LocalScale.y, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void CenterGate_IsAnOutlineNotAFilledBox()
        {
            const float thickness = 0.04f;
            var eased = DefenseWindowMark.EaseInCubic(0.6f);
            Span<DefenseGateEdge> edges = stackalloc DefenseGateEdge[4];
            var count = DefenseWindowMark.EvaluateEdges(
                AttackIndicatorOrigin.Center,
                eased,
                0.2f,
                thickness,
                edges);

            Assert.That(count, Is.EqualTo(4));
            for (var i = 0; i < count; i++)
            {
                var thinOnX = edges[i].LocalScale.x <= thickness + 0.0001f;
                var thinOnY = edges[i].LocalScale.y <= thickness + 0.0001f;
                Assert.That(thinOnX ^ thinOnY, Is.True, "Edge {0} should be thin on exactly one axis.", i);
            }
        }
    }
}

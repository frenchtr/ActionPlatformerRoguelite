using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Tooltips;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Tooltips
{
    public sealed class TooltipPlacementTests
    {
        [Test]
        public void Place_KeepsThePanelInsideTheCanvas_WhenTheAnchorIsNearTheTopRight()
        {
            var canvas = new Rect(-960f, -540f, 1920f, 1080f);
            var anchor = new Rect(900f, 500f, 36f, 36f);
            var size = new Vector2(280f, 160f);

            var placed = TooltipPlacement.Place(canvas, anchor, size);

            Assert.That(placed.x, Is.GreaterThanOrEqualTo(canvas.xMin + TooltipPlacement.Margin));
            Assert.That(placed.x + size.x, Is.LessThanOrEqualTo(canvas.xMax - TooltipPlacement.Margin));
            Assert.That(placed.y, Is.LessThanOrEqualTo(canvas.yMax - TooltipPlacement.Margin));
            Assert.That(placed.y - size.y, Is.GreaterThanOrEqualTo(canvas.yMin + TooltipPlacement.Margin));
        }

        [Test]
        public void Place_SitsToTheRightOfTheAnchor_WhenThereIsRoom()
        {
            var canvas = new Rect(-960f, -540f, 1920f, 1080f);
            var anchor = new Rect(-40f, -20f, 36f, 36f);
            var size = new Vector2(280f, 160f);

            var placed = TooltipPlacement.Place(canvas, anchor, size);

            Assert.That(placed.x, Is.EqualTo(anchor.xMax + TooltipPlacement.Gap).Within(0.01f));
        }
    }
}

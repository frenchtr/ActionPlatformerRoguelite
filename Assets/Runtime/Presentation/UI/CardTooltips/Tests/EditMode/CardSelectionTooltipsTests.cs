using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.CardTooltips;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.CardTooltips
{
    public class CardSelectionTooltipsTests
    {
        [Test]
        public void Selection_ShowsTheMatchingBreakdownInTheSidePanel()
        {
            var host = new GameObject(nameof(Selection_ShowsTheMatchingBreakdownInTheSidePanel));
            try
            {
                var panel = CardTooltipPanel.Ensure(host.transform);
                var tooltips = host.AddComponent<CardSelectionTooltips>();
                var selected = 0;
                tooltips.Bind(
                    panel,
                    () => selected,
                    index => "Card " + index + " breakdown");

                tooltips.Refresh();
                Assert.That(panel.IsVisible, Is.True);
                Assert.That(tooltips.SelectedIndex, Is.EqualTo(0));
                Assert.That(ReadBody(panel), Is.EqualTo("Card 0 breakdown"));

                selected = 1;
                tooltips.Refresh();
                Assert.That(tooltips.SelectedIndex, Is.EqualTo(1));
                Assert.That(ReadBody(panel), Is.EqualTo("Card 1 breakdown"));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void Cancel_ClosesThePanelAndLeavesOneWayOut()
        {
            var host = new GameObject(nameof(Cancel_ClosesThePanelAndLeavesOneWayOut));
            try
            {
                var panel = CardTooltipPanel.Ensure(host.transform);
                var tooltips = host.AddComponent<CardSelectionTooltips>();
                tooltips.Bind(panel, () => 0, _ => "All tooltips together");
                tooltips.Refresh();

                Assert.That(panel.IsVisible, Is.True);
                Assert.That(tooltips.TryHandleCancel(), Is.True);
                Assert.That(panel.IsVisible, Is.False);
                Assert.That(tooltips.TryHandleCancel(), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        private static string ReadBody(CardTooltipPanel panel)
        {
            var body = panel.GetComponentInChildren<TMPro.TMP_Text>(true);
            Assert.That(body, Is.Not.Null);
            return body.text;
        }
    }
}

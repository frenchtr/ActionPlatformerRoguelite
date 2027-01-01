using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs.EventDialog;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Dialogs.EventDialog
{
    public sealed class EventDialogTradeViewTests
    {
        private const string PrefabPath = "Assets/Runtime/Content/Dialogs/EventDialog/EventDialog.prefab";

        [Test]
        public void Show_TradeWidensTheWindowAndPutsThePromptUnderBothIcons()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var sacrificeTexture = new Texture2D(4, 4);
            var replacementTexture = new Texture2D(4, 4);
            var sacrifice = Sprite.Create(sacrificeTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            var replacement = Sprite.Create(replacementTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            try
            {
                var view = root.GetComponent<EventDialogView>();
                var window = root.transform.Find("Panel/Window") as RectTransform;
                Assert.That(view, Is.Not.Null);
                Assert.That(window, Is.Not.Null);
                var restingWidth = window.sizeDelta.x;

                view.Show(
                    "Broker",
                    "A trader",
                    "Give me Ember. Take Frost.",
                    string.Empty,
                    new[] { "Accept", "Leave" },
                    new EventDialogTrade(sacrifice, "Ember", replacement, "Frost", EventDialogTrade.DefaultPrompt));

                Assert.That(window.sizeDelta.x, Is.EqualTo(1200f).Within(0.01f));
                var trade = root.transform.Find("Panel/Window/Body/Trade");
                Assert.That(trade, Is.Not.Null);
                Assert.That(trade.gameObject.activeSelf, Is.True);
                Assert.That(trade.GetComponent<LayoutElement>().minHeight, Is.GreaterThanOrEqualTo(320f));

                var sacrificeIcon = trade.Find("Icons/Sacrifice/Plate/SacrificeIcon").GetComponent<Image>();
                var replacementIcon = trade.Find("Icons/Replacement/Plate/ReplacementIcon").GetComponent<Image>();
                var tradeIcon = trade.Find("Icons/TradeIcon").GetComponent<Image>();
                var prompt = trade.Find("Prompt").GetComponent<TMP_Text>();
                Assert.That(sacrificeIcon.sprite, Is.EqualTo(sacrifice));
                Assert.That(replacementIcon.sprite, Is.EqualTo(replacement));
                var sacrificePlate = trade.Find("Icons/Sacrifice/Plate");
                var replacementPlate = trade.Find("Icons/Replacement/Plate");
                Assert.That(sacrificePlate.GetComponent<Image>().raycastTarget, Is.True);
                Assert.That(replacementPlate.GetComponent<Image>().raycastTarget, Is.True);
                Assert.That(sacrificePlate.GetComponent<TradeBoonPlate>(), Is.Not.Null);
                Assert.That(replacementPlate.GetComponent<Selectable>(), Is.Not.Null);
                Assert.That(tradeIcon.sprite, Is.EqualTo(EventDialogTradeMark.Sprite));
                Assert.That(prompt.text, Is.EqualTo("Trade"));
                Assert.That(trade.GetChild(trade.childCount - 1).name, Is.EqualTo("Prompt"));
                Assert.That(root.transform.Find("Panel/Window/Body/Line").gameObject.activeSelf, Is.False);

                view.Show("Broker", "A trader", "Done.", string.Empty, new[] { "Continue" });

                Assert.That(window.sizeDelta.x, Is.EqualTo(restingWidth).Within(0.01f));
                Assert.That(trade.gameObject.activeSelf, Is.False);
                Assert.That(root.transform.Find("Panel/Window/Body/Line").gameObject.activeSelf, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(sacrifice);
                Object.DestroyImmediate(replacement);
                Object.DestroyImmediate(sacrificeTexture);
                Object.DestroyImmediate(replacementTexture);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}

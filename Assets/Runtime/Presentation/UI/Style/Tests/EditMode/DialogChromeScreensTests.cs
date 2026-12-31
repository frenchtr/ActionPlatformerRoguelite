using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Style
{
    public sealed class DialogChromeScreensTests
    {
        [Test]
        public void Pause_UsesTheDialogPanelAndOptions()
        {
            var root = Load("Assets/Runtime/Content/UI/Screens/Pause/PauseScreen.prefab");
            Assert.That(Find(root.transform, "Dim").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Dimmer));
            var card = Find(root.transform, "Card");
            Assert.That(card.GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Panel));
            Assert.That(Find(card, "EmberRim").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Ember));
            var title = Find(card, "Title").GetComponent<TMP_Text>();
            Assert.That(title.color, Is.EqualTo(DialogChromePalette.Ink));
            Assert.That(title.fontSize, Is.EqualTo(UiTypeScale.ScreenTitle));
            var resume = Find(card, "ResumeButton").GetComponent<Button>();
            Assert.That(resume.colors.normalColor, Is.EqualTo(DialogChromePalette.Option));
            Assert.That(resume.GetComponent<DialogOptionChrome>(), Is.Not.Null);
            var settings = Find(card, "SettingsButton").GetComponent<Button>();
            Assert.That(settings.colors.normalColor, Is.EqualTo(DialogChromePalette.Option));
            Assert.That(settings.GetComponent<DialogOptionChrome>(), Is.Not.Null);
            Assert.That(Find(settings.transform, "Label").GetComponent<TMP_Text>().text, Is.EqualTo("Settings"));

            foreach (var rowName in new[] { "MasterRow", "MusicRow", "AmbienceRow", "SfxRow" })
            {
                var row = Find(card, rowName);
                var rowLabel = Find(row, "Label").GetComponent<TMP_Text>();
                Assert.That(rowLabel.color, Is.EqualTo(DialogChromePalette.InkDim));
                Assert.That(rowLabel.fontSize, Is.EqualTo(UiTypeScale.Body));
                Assert.That(Find(row, "Fill").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Ember));
                var track = Find(row, "Background").GetComponent<RectTransform>();
                var fillArea = Find(row, "Fill Area").GetComponent<RectTransform>();
                Assert.That(track.anchorMin.y, Is.EqualTo(fillArea.anchorMin.y));
                Assert.That(track.anchorMax.y, Is.EqualTo(fillArea.anchorMax.y));
                Assert.That(track.sizeDelta.y, Is.EqualTo(0f));
                Assert.That(Find(row, "Background").GetComponent<Image>().raycastTarget, Is.True);
                Assert.That(Find(row, "Handle").GetComponent<RectTransform>().sizeDelta, Is.EqualTo(new Vector2(8f, 8f)));
                Assert.That(Find(row, "Slider").GetComponent<VolumeRowChrome>(), Is.Not.Null);
                var percent = Find(row, "Percent").GetComponent<TMP_Text>();
                Assert.That(percent.color, Is.EqualTo(DialogChromePalette.Ink));
                Assert.That(percent.fontSize, Is.EqualTo(UiTypeScale.Readout));
            }

            var back = Find(card, "BackButton").GetComponent<Button>();
            Assert.That(back.GetComponent<DialogOptionChrome>(), Is.Not.Null);
            Assert.That(Find(back.transform, "Label").GetComponent<TMP_Text>().text, Is.EqualTo("Back"));
        }

        [Test]
        public void Offering_UsesTheDialogWindowAndOptionCards()
        {
            var root = Load("Assets/Runtime/Content/UI/Screens/Offering/OfferingMenu.prefab");
            Assert.That(Find(root.transform, "Dimmer").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Dimmer));
            var window = Find(root.transform, "Window");
            Assert.That(window.GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Panel));
            Assert.That(Find(window, "EmberRim").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Ember));
            var card = Find(root.transform, "Card0").GetComponent<Button>();
            Assert.That(card.colors.normalColor, Is.EqualTo(DialogChromePalette.Option));
            Assert.That(card.GetComponent<DialogOptionChrome>(), Is.Not.Null);
            var reroll = Find(root.transform, "Reroll").GetComponent<Button>();
            Assert.That(reroll.colors.normalColor, Is.EqualTo(DialogChromePalette.EmberDeep));
        }

        [Test]
        public void Shop_UsesTheDialogPanelAndOptionCards()
        {
            var root = Load("Assets/Runtime/Content/UI/Screens/Shop/ShopMenu.prefab");
            Assert.That(Find(root.transform, "Dimmer").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Dimmer));
            var panel = Find(root.transform, "Panel");
            Assert.That(panel.GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Panel));
            Assert.That(Find(panel, "EmberRim").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(Find(panel, "GoldLabel").GetComponent<TMP_Text>().color, Is.EqualTo(DialogChromePalette.Ember));
            var card = Find(root.transform, "Card_0").GetComponent<Button>();
            Assert.That(card.colors.normalColor, Is.EqualTo(DialogChromePalette.Option));
            var leave = Find(panel, "LeaveButton").GetComponent<Button>();
            Assert.That(leave.colors.normalColor, Is.EqualTo(DialogChromePalette.Option));
            Assert.That(leave.GetComponent<DialogOptionChrome>(), Is.Not.Null);
        }

        [Test]
        public void RunSummary_UsesTheDialogWindow()
        {
            var root = Load("Assets/Runtime/Content/UI/Screens/RunSummary/RunSummaryScreen.prefab");
            var panel = Find(root.transform, "Panel");
            Assert.That(panel.GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Dimmer));
            var window = Find(panel, "Window");
            Assert.That(window.GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Panel));
            Assert.That(window.GetComponent<RectTransform>().sizeDelta.x, Is.EqualTo(880f));
            Assert.That(Find(window, "EmberRim").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Ember));
            var title = Find(window, "Title").GetComponent<TMP_Text>();
            Assert.That(title.color, Is.EqualTo(DialogChromePalette.Ink));
            Assert.That(title.fontSize, Is.EqualTo(UiTypeScale.ScreenTitle));
            var row = Load("Assets/Runtime/Content/UI/Screens/RunSummary/RunChoiceRow.prefab");
            Assert.That(row.GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Option));
            Assert.That(Find(row.transform, "Source").GetComponent<TMP_Text>().color, Is.EqualTo(DialogChromePalette.Ember));
        }

        [Test]
        public void HudFrames_UseTheDialogPalette()
        {
            var health = Load("Assets/Runtime/Content/UI/HUD/HealthBar/HealthBar.prefab");
            Assert.That(Find(health.transform, "BackgroundImage").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Panel));
            Assert.That(Find(health.transform, "BorderImage").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Hairline));

            var prompt = Load("Assets/Runtime/Content/UI/HUD/InteractPrompt/InteractPrompt.prefab");
            var promptPanel = Find(prompt.transform, "Panel");
            Assert.That(promptPanel.GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Panel));
            Assert.That(Find(promptPanel, "EmberRim").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(Find(promptPanel, "Label").GetComponent<TMP_Text>().color, Is.EqualTo(DialogChromePalette.Ink));

            var banner = Load("Assets/Runtime/Content/UI/HUD/RoomClearedBanner/RoomClearedBanner.prefab");
            Assert.That(Find(banner.transform, "BackgroundImage").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Panel));
            Assert.That(Find(banner.transform, "Label").GetComponent<TMP_Text>().color, Is.EqualTo(DialogChromePalette.Ink));
            Assert.That(Find(banner.transform, "AccentLine").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Ember));

            var levelUp = Load("Assets/Runtime/Content/UI/HUD/PendingOfferingBadge/PendingOfferingBadge.prefab");
            Assert.That(levelUp.GetComponent<DialogOptionChrome>(), Is.Not.Null);
            Assert.That(levelUp.GetComponent<RectTransform>().sizeDelta.y, Is.EqualTo(52f));
            var levelUpLabel = Find(levelUp.transform, "Label").GetComponent<TMP_Text>();
            Assert.That(levelUpLabel.fontSize, Is.EqualTo(UiTypeScale.Button));
            Assert.That(levelUpLabel.color, Is.EqualTo(DialogChromePalette.Ink));
            Assert.That(Find(levelUp.transform, "Badge").GetComponent<RectTransform>().anchoredPosition.x, Is.LessThan(0f));

            var currency = Load("Assets/Runtime/Content/UI/Hub/HubCurrencyHud.prefab");
            Assert.That(Find(currency.transform, "Currency").GetComponent<TMP_Text>().color, Is.EqualTo(DialogChromePalette.Ember));

            var runCurrency = Load("Assets/Runtime/Content/UI/HUD/RunCurrency/RunCurrency.prefab");
            Assert.That(Find(runCurrency.transform, "BackgroundImage").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Panel));
            Assert.That(Find(runCurrency.transform, "EmberRim").GetComponent<Image>().color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(Find(runCurrency.transform, "Gold").GetComponent<TMP_Text>().color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(Find(runCurrency.transform, "Currency").GetComponent<TMP_Text>().color, Is.EqualTo(DialogChromePalette.Ember));
        }

        private static GameObject Load(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path);
            return prefab;
        }

        private static Transform Find(Transform root, string name)
        {
            var found = FindOrNull(root, name);
            Assert.That(found, Is.Not.Null, "Missing " + name);
            return found;
        }

        private static Transform FindOrNull(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            for (var i = 0; i < root.childCount; i++)
            {
                var found = FindOrNull(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}

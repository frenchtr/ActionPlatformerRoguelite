using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Hub.MetaShop
{
    public sealed class MetaShopDialogStyleTests
    {
        private const string ShopPath = "Assets/Runtime/Content/UI/Hub/MetaShop/MetaShop.prefab";
        private const string RowPath = "Assets/Runtime/Content/UI/Hub/MetaShop/MetaShopRow.prefab";

        [Test]
        public void ShopPrefab_UsesTheEventDialogWindow()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShopPath);
            Assert.That(prefab, Is.Not.Null);

            var dimmer = Find(prefab.transform, "Dimmer").GetComponent<Image>();
            var window = Find(prefab.transform, "Background").GetComponent<RectTransform>();
            var windowImage = window.GetComponent<Image>();
            var rim = Find(prefab.transform, "EmberRim").GetComponent<Image>();
            var title = Find(prefab.transform, "Title").GetComponent<TextMeshProUGUI>();
            var balance = Find(prefab.transform, "Balance").GetComponent<TextMeshProUGUI>();
            var close = Find(prefab.transform, "CloseButton").GetComponent<Button>();

            Assert.That(dimmer.color, Is.EqualTo(DialogChromePalette.Dimmer));
            Assert.That(windowImage.color, Is.EqualTo(DialogChromePalette.Panel));
            Assert.That(window.sizeDelta.x, Is.EqualTo(880f));
            Assert.That(window.sizeDelta.y, Is.EqualTo(664f));
            Assert.That(window.anchorMin.y, Is.EqualTo(0f));
            Assert.That(window.anchoredPosition.y, Is.EqualTo(48f));
            Assert.That(rim.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(title.color, Is.EqualTo(DialogChromePalette.Ink));
            Assert.That(title.fontSize, Is.EqualTo(UiTypeScale.ScreenTitle));
            Assert.That(balance.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(close.colors.normalColor, Is.EqualTo(DialogChromePalette.Option));
            Assert.That(close.colors.selectedColor, Is.EqualTo(DialogChromePalette.OptionSelected));
            Assert.That(close.GetComponent<MetaShopChoiceChrome>(), Is.Not.Null);

            var actions = new SerializedObject(prefab.GetComponent<MetaShopScreen>()).FindProperty("actions");
            Assert.That(actions.objectReferenceValue, Is.Not.Null);
            Assert.That(actions.objectReferenceValue.name, Is.EqualTo("InputSystem_Actions"));
        }

        [Test]
        public void RowPrefab_UsesOptionChrome()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RowPath);
            Assert.That(prefab, Is.Not.Null);

            var button = prefab.GetComponent<Button>();
            var chrome = prefab.GetComponent<MetaShopChoiceChrome>();
            var title = Find(prefab.transform, "Title").GetComponent<TextMeshProUGUI>();
            var description = Find(prefab.transform, "Description").GetComponent<TextMeshProUGUI>();
            var cost = Find(prefab.transform, "Cost").GetComponent<TextMeshProUGUI>();

            Assert.That(button, Is.Not.Null);
            Assert.That(chrome, Is.Not.Null);
            Assert.That(button.colors.normalColor, Is.EqualTo(DialogChromePalette.Option));
            Assert.That(button.colors.highlightedColor, Is.EqualTo(DialogChromePalette.OptionHover));
            Assert.That(title.fontSize, Is.EqualTo(UiTypeScale.CardTitle));
            Assert.That(description.fontSize, Is.EqualTo(UiTypeScale.Body));
            Assert.That(prefab.GetComponent<LayoutElement>().minHeight, Is.EqualTo(138f));
            Assert.That(cost.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(Find(prefab.transform, "Accent"), Is.Not.Null);
            Assert.That(Find(prefab.transform, "Stroke"), Is.Not.Null);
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

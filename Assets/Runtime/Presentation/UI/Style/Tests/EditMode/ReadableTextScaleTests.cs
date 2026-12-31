using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Style
{
    public sealed class ReadableTextScaleTests
    {
        [Test]
        public void PlayerFacingPrefabs_KeepTextAtLeastStackCount()
        {
            var guids = AssetDatabase.FindAssets("t:Prefab", new[]
            {
                "Assets/Runtime/Content/UI",
                "Assets/Runtime/Content/Offerings",
                "Assets/Runtime/Content/Vitals",
                "Assets/Runtime/Content/Runs",
                "Assets/Runtime/Content/Homes",
                "Assets/Runtime/Content/Shops",
                "Assets/Runtime/Content/Dialogs",
                "Assets/Runtime/Content/Encounters",
                "Assets/Runtime/Content/Boons",
                "Assets/Runtime/Content/Conditions",
                "Assets/Runtime/Content/Experience",
                "Assets/Runtime/Content/Abilities",
                "Assets/Runtime/Content/Combat",
            });
            var tooSmall = new List<string>();
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    continue;
                }

                foreach (var text in prefab.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.fontSize < UiTypeScale.StackCount)
                    {
                        tooSmall.Add(path + " " + text.name + " " + text.fontSize);
                    }
                }
            }

            Assert.That(tooSmall, Is.Empty);
        }

        [Test]
        public void MetaShop_UsesTheReadableScale()
        {
            var shop = Load("Assets/Runtime/Content/Homes/MetaShop/MetaShop.prefab");
            Assert.That(Font(shop, "Title"), Is.EqualTo(UiTypeScale.ScreenTitle));
            Assert.That(Font(shop, "Balance"), Is.EqualTo(UiTypeScale.Readout));
            Assert.That(Font(shop, "Label"), Is.EqualTo(UiTypeScale.Button));

            var row = Load("Assets/Runtime/Content/Homes/MetaShop/MetaShopRow.prefab");
            Assert.That(Font(row, "Title"), Is.EqualTo(UiTypeScale.CardTitle));
            Assert.That(Font(row, "Description"), Is.EqualTo(UiTypeScale.Body));
            Assert.That(Font(row, "Cost"), Is.EqualTo(UiTypeScale.Caption));
            Assert.That(Font(row, "Status"), Is.EqualTo(UiTypeScale.Caption));
            Assert.That(Font(row, "Label"), Is.EqualTo(UiTypeScale.CompactButton));
        }

        [Test]
        public void ChoiceScreens_UseTheReadableScale()
        {
            var dialog = Load("Assets/Runtime/Content/Dialogs/EventDialog/EventDialog.prefab");
            Assert.That(Font(dialog, "Line"), Is.EqualTo(UiTypeScale.DialogLine));
            Assert.That(Font(dialog, "Verb"), Is.EqualTo(UiTypeScale.Body));
            Assert.That(FontStyle(dialog, "Line"), Is.EqualTo(FontStyles.Italic));
            Assert.That(FontStyle(dialog, "Verb"), Is.EqualTo(FontStyles.Normal));
            Assert.That(Font(dialog, "Speaker"), Is.EqualTo(UiTypeScale.DialogLine));
            Assert.That(Font(dialog, "Role"), Is.EqualTo(UiTypeScale.Caption));
            Assert.That(Font(dialog, "Hint"), Is.EqualTo(UiTypeScale.Caption));
            Assert.That(Font(dialog, "Rule"), Is.EqualTo(UiTypeScale.Caption));
            Assert.That(Font(dialog, "Key"), Is.EqualTo(UiTypeScale.Chip));

            var offering = Load("Assets/Runtime/Content/Offerings/OfferingMenu.prefab");
            Assert.That(Font(offering, "Description"), Is.EqualTo(UiTypeScale.Body));

            var shop = Load("Assets/Runtime/Content/Shops/ShopMenu/ShopMenu.prefab");
            Assert.That(Font(shop, "Description"), Is.EqualTo(UiTypeScale.Body));
            Assert.That(Font(shop, "Price"), Is.EqualTo(UiTypeScale.Caption));
        }

        private static float Font(GameObject root, string name)
        {
            return Text(root, name).fontSize;
        }

        private static FontStyles FontStyle(GameObject root, string name)
        {
            return Text(root, name).fontStyle;
        }

        private static TMP_Text Text(GameObject root, string name)
        {
            var text = Find(root.transform, name).GetComponent<TMP_Text>();
            Assert.That(text, Is.Not.Null, name);
            return text;
        }

        private static GameObject Load(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path);
            return prefab;
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name && root.GetComponent<TMP_Text>() != null)
            {
                return root;
            }

            for (var i = 0; i < root.childCount; i++)
            {
                var found = Find(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}

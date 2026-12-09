using NUnit.Framework;
using PrimeTween;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.FloatingText;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Style;
using UnityEditor;
using UnityEngine;
using FloatingTextWidget = TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.FloatingText.FloatingText;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.FloatingText
{
    public class FloatingTextPrefabStyleTests
    {
        private const string PrefabPath = "Assets/Runtime/UI/HUD/FloatingText/FloatingText.prefab";
        private const string HudPath = "Assets/Runtime/UI/HUD/HUD.prefab";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string DamageStylePath = "Assets/Runtime/UI/HUD/FloatingText/Damage.asset";
        private const string HealStylePath = "Assets/Runtime/UI/HUD/FloatingText/Heal.asset";
        private const string GoldStylePath = "Assets/Runtime/UI/HUD/FloatingText/Gold.asset";

        [Test]
        public void Number_UsesTheUiFontAtCombatSize()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var text = prefab.GetComponentInChildren<TMP_Text>(true);

            Assert.That(text, Is.Not.Null);
            Assert.That(text.font, Is.SameAs(font));
            Assert.That(text.fontSize, Is.EqualTo(48f));
            Assert.That(text.raycastTarget, Is.False);
            Assert.That(text.horizontalAlignment, Is.EqualTo(HorizontalAlignmentOptions.Center));
            Assert.That(text.fontStyle, Is.EqualTo(FontStyles.Normal));
        }

        [Test]
        public void Styles_PackEmberDamageAndInkHeals()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var damage = AssetDatabase.LoadAssetAtPath<FloatingTextStyle>(DamageStylePath);
            var heal = AssetDatabase.LoadAssetAtPath<FloatingTextStyle>(HealStylePath);

            Assert.That(damage, Is.Not.Null);
            Assert.That(heal, Is.Not.Null);
            AssertNear(damage.Color, DialogChromePalette.Ember);
            AssertNear(heal.Color, DialogChromePalette.Ink);
            Assert.That(damage.Font, Is.SameAs(font));
            Assert.That(heal.Font, Is.SameAs(font));
            Assert.That(damage.FontSize, Is.EqualTo(48f));
            Assert.That(heal.FontSize, Is.EqualTo(48f));
            Assert.That(damage.FontStyle, Is.EqualTo(FontStyles.Normal));
            Assert.That(heal.FontStyle, Is.EqualTo(FontStyles.Normal));
        }

        [Test]
        public void GoldStyle_UsesEmber()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var gold = AssetDatabase.LoadAssetAtPath<FloatingTextStyle>(GoldStylePath);

            Assert.That(gold, Is.Not.Null);
            AssertNear(gold.Color, DialogChromePalette.Ember);
            Assert.That(gold.Font, Is.SameAs(font));
            Assert.That(gold.FontSize, Is.EqualTo(48f));
            Assert.That(gold.FontStyle, Is.EqualTo(FontStyles.Normal));
        }

        [Test]
        public void Show_AppliesStyleWithoutAPrefix()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var damageStyle = AssetDatabase.LoadAssetAtPath<FloatingTextStyle>(DamageStylePath);
            var healStyle = AssetDatabase.LoadAssetAtPath<FloatingTextStyle>(HealStylePath);
            var instance = Object.Instantiate(prefab);
            var view = instance.GetComponent<FloatingTextView>();

            view.Show(new Vector2(12f, 34f), "12", damageStyle);
            view.Show(new Vector2(12f, 34f), "8", healStyle);

            var damage = FindShown(instance, "12");
            var heal = FindShown(instance, "8");
            Assert.That(damage.color, Is.EqualTo(damageStyle.Color));
            Assert.That(heal.color, Is.EqualTo(healStyle.Color));
            Assert.That(damage.font, Is.SameAs(damageStyle.Font));
            Assert.That(damage.fontSize, Is.EqualTo(damageStyle.FontSize));
            Assert.That(heal.text, Does.Not.Contain("+"));
            Assert.That(damage.rectTransform.anchoredPosition.x, Is.EqualTo(12f).Within(0.01f));
            Assert.That(damage.rectTransform.pivot.y, Is.EqualTo(0f).Within(0.001f));

            Tween.StopAll(instance);
            Object.DestroyImmediate(instance);
        }

        [Test]
        public void Hud_InstancesTheWidgetOnTheSharedSignalBus()
        {
            var hud = PrefabUtility.LoadPrefabContents(HudPath);
            try
            {
                var widget = hud.GetComponentInChildren<FloatingTextWidget>(true);
                Assert.That(widget, Is.Not.Null);
                var serialized = new SerializedObject(widget);
                var bus = serialized.FindProperty("signalBus").objectReferenceValue;
                Assert.That(bus, Is.Not.Null);
                Assert.That(
                    AssetDatabase.GetAssetPath(bus),
                    Is.EqualTo("Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset"));
                Assert.That(
                    AssetDatabase.GetAssetPath(serialized.FindProperty("damageStyle").objectReferenceValue),
                    Is.EqualTo(DamageStylePath));
                Assert.That(
                    AssetDatabase.GetAssetPath(serialized.FindProperty("healStyle").objectReferenceValue),
                    Is.EqualTo(HealStylePath));
                Assert.That(
                    AssetDatabase.GetAssetPath(serialized.FindProperty("goldStyle").objectReferenceValue),
                    Is.EqualTo(GoldStylePath));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(hud);
            }
        }

        private static TMP_Text FindShown(GameObject root, string label)
        {
            var texts = root.GetComponentsInChildren<TMP_Text>(true);
            for (var i = 0; i < texts.Length; i++)
            {
                if (texts[i].gameObject.activeInHierarchy && texts[i].text == label)
                {
                    return texts[i];
                }
            }

            Assert.Fail("No active label " + label);
            return null;
        }

        private static void AssertNear(Color actual, Color expected)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(0.001f));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(0.001f));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(0.001f));
            Assert.That(actual.a, Is.EqualTo(expected.a).Within(0.001f));
        }
    }
}

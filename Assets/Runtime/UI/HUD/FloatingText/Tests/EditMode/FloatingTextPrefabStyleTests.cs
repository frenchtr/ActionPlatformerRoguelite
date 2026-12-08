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

        [Test]
        public void Number_UsesTheUiFontAndButtonSize()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var text = prefab.GetComponentInChildren<TMP_Text>(true);

            Assert.That(text, Is.Not.Null);
            Assert.That(text.font, Is.SameAs(font));
            Assert.That(text.fontSize, Is.EqualTo(UiTypeScale.Button));
            Assert.That(text.raycastTarget, Is.False);
            Assert.That(text.horizontalAlignment, Is.EqualTo(HorizontalAlignmentOptions.Center));
            Assert.That(text.fontStyle, Is.EqualTo(FontStyles.Normal));
        }

        [Test]
        public void Colors_AreEmberForDamageAndInkForHeals()
        {
            Assert.That(FloatingTextView.ColorFor(FloatingTextKind.Damage), Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(FloatingTextView.ColorFor(FloatingTextKind.Heal), Is.EqualTo(DialogChromePalette.Ink));
        }

        [Test]
        public void Show_AppliesKindColorWithoutAPrefix()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var instance = Object.Instantiate(prefab);
            var view = instance.GetComponent<FloatingTextView>();

            view.Show(new Vector2(12f, 34f), "12", FloatingTextKind.Damage);
            view.Show(new Vector2(12f, 34f), "8", FloatingTextKind.Heal);

            var damage = FindShown(instance, "12");
            var heal = FindShown(instance, "8");
            Assert.That(damage.color, Is.EqualTo(DialogChromePalette.Ember));
            Assert.That(heal.color, Is.EqualTo(DialogChromePalette.Ink));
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
    }
}

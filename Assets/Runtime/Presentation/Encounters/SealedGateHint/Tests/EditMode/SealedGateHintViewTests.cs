using System.Reflection;
using NUnit.Framework;
using PrimeTween;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.SealedGateHint;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Encounters.SealedGateHint
{
    public class SealedGateHintViewTests
    {
        private const string PrefabPath = "Assets/Runtime/Content/Encounters/SealedGateHint/SealedGateHint.prefab";
        private const string HudPath = "Assets/Runtime/Content/UI/HUD/HUD.prefab";

        [Test]
        public void Show_FadesInAndPulsesFromTheCenter_HideFadesBackToRest()
        {
            var root = new GameObject(
                "SealedGateHint",
                typeof(RectTransform),
                typeof(CanvasGroup),
                typeof(SealedGateHintView));
            try
            {
                var rect = root.GetComponent<RectTransform>();
                rect.pivot = new Vector2(0.5f, 0.5f);
                var group = root.GetComponent<CanvasGroup>();
                var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelGo.transform.SetParent(root.transform, false);
                var label = labelGo.GetComponent<TextMeshProUGUI>();
                var view = root.GetComponent<SealedGateHintView>();
                Set(view, "canvasGroup", group);
                Set(view, "labelText", label);
                Set(view, "pulseScale", SealedGateHintView.PulsePeakScale);
                Set(view, "fadeInSettings", new TweenSettings(0.28f, Ease.OutCubic));
                Set(view, "fadeOutSettings", new TweenSettings(0.22f, Ease.InCubic));
                Set(view, "pulseSettings", new TweenSettings(
                    0.8f,
                    Ease.InOutSine,
                    cycles: -1,
                    cycleMode: CycleMode.Yoyo));

                view.Hide();
                Assert.That(group.alpha, Is.EqualTo(0f));

                view.Show();

                Assert.That(label.text, Is.EqualTo(SealedGateHintView.Copy));
                Assert.That(SealedGateHintView.Copy, Is.EqualTo("Clear the room first"));
                Assert.That(label.color, Is.EqualTo(DialogChromePalette.Ink));
                Assert.That(root.activeSelf, Is.True);
                Assert.That(group.alpha, Is.LessThan(1f));
                Assert.That(TweenOf(view, "fadeTween").isAlive, Is.True);
                Assert.That(TweenOf(view, "pulseTween").isAlive, Is.True);
                Assert.That(rect.pivot, Is.EqualTo(new Vector2(0.5f, 0.5f)));

                TweenOf(view, "fadeTween").Complete();
                TweenOf(view, "pulseTween").Complete();

                Assert.That(group.alpha, Is.EqualTo(1f).Within(0.001f));
                Assert.That(rect.localScale.x, Is.EqualTo(SealedGateHintView.PulsePeakScale).Within(0.001f));
                Assert.That(rect.localScale.y, Is.EqualTo(SealedGateHintView.PulsePeakScale).Within(0.001f));

                group.alpha = 0.4f;
                view.Show();
                Assert.That(group.alpha, Is.EqualTo(0.4f).Within(0.001f));
                Assert.That(TweenOf(view, "fadeTween").isAlive, Is.False);

                view.Hide();

                Assert.That(root.activeSelf, Is.True);
                Assert.That(TweenOf(view, "pulseTween").isAlive, Is.False);
                Assert.That(TweenOf(view, "fadeTween").isAlive, Is.True);
                Assert.That(TweenOf(view, "settleTween").isAlive, Is.True);
                TweenOf(view, "fadeTween").Complete();
                TweenOf(view, "settleTween").Complete();

                Assert.That(group.alpha, Is.EqualTo(0f).Within(0.001f));
                Assert.That(rect.localScale, Is.EqualTo(Vector3.one));
            }
            finally
            {
                Tween.StopAll(root);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Prefab_SitsOnTheBannerAnchor_AndFadesInsteadOfToggling()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            var rect = prefab.GetComponent<RectTransform>();
            var group = prefab.GetComponent<CanvasGroup>();
            var view = prefab.GetComponent<SealedGateHintView>();
            var serialized = new SerializedObject(view);
            var pulse = serialized.FindProperty("pulseSettings");

            Assert.That(rect.anchorMin, Is.EqualTo(new Vector2(0.5f, 0.72f)));
            Assert.That(rect.anchorMax, Is.EqualTo(new Vector2(0.5f, 0.72f)));
            Assert.That(rect.pivot, Is.EqualTo(new Vector2(0.5f, 0.5f)));
            Assert.That(rect.anchoredPosition, Is.EqualTo(Vector2.zero));
            Assert.That(group.alpha, Is.EqualTo(0f));
            Assert.That(group.blocksRaycasts, Is.False);
            Assert.That(prefab.transform.Find("Panel").gameObject.activeSelf, Is.True);
            Assert.That(serialized.FindProperty("pulseScale").floatValue, Is.EqualTo(SealedGateHintView.PulsePeakScale));
            Assert.That(serialized.FindProperty("fadeInSettings").FindPropertyRelative("duration").floatValue, Is.GreaterThan(0f));
            Assert.That(serialized.FindProperty("fadeOutSettings").FindPropertyRelative("duration").floatValue, Is.GreaterThan(0f));
            Assert.That(pulse.FindPropertyRelative("cycles").intValue, Is.EqualTo(-1));
            Assert.That(pulse.FindPropertyRelative("cycleMode").enumValueIndex, Is.EqualTo((int)CycleMode.Yoyo));
        }

        [Test]
        public void Hud_PlacesTheHintOnTheBannerAnchor()
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);
            var hint = Find(hud.transform, "SealedGateHint").GetComponent<RectTransform>();
            var banner = Find(hud.transform, "RoomClearedBanner").GetComponent<RectTransform>();

            Assert.That(hint.anchorMin, Is.EqualTo(banner.anchorMin));
            Assert.That(hint.anchorMax, Is.EqualTo(banner.anchorMax));
            Assert.That(hint.pivot, Is.EqualTo(new Vector2(0.5f, 0.5f)));
            Assert.That(hint.anchoredPosition, Is.EqualTo(Vector2.zero));
        }

        private static Tween TweenOf(SealedGateHintView view, string field)
        {
            return (Tween)typeof(SealedGateHintView).GetField(
                field,
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
        }

        private static void Set(object target, string field, object value)
        {
            typeof(SealedGateHintView).GetField(
                field,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name)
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

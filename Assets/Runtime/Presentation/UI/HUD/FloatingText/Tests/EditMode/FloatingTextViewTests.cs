using NUnit.Framework;
using PrimeTween;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.FloatingText;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.FloatingText
{
    public class FloatingTextViewTests
    {
        private const string PrefabPath = "Assets/Runtime/Content/UI/HUD/FloatingText/FloatingText.prefab";
        private const string DamageStylePath = "Assets/Runtime/Content/UI/HUD/FloatingText/Damage.asset";

        [Test]
        public void SameBody_StepsNewNumbersToEitherSide()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            var view = instance.GetComponent<FloatingTextView>();
            var style = AssetDatabase.LoadAssetAtPath<FloatingTextStyle>(DamageStylePath);
            var body = new object();
            var point = new Vector2(12f, 34f);

            view.Show(point, "12", style, body);
            view.Show(point, "8", style, body);
            view.Show(point, "3", style, body);

            AssertX(FindShown(instance, "12"), 12f);
            AssertX(FindShown(instance, "8"), 92f);
            AssertX(FindShown(instance, "3"), -68f);
            Assert.That(FindShown(instance, "8").rectTransform.anchoredPosition.y, Is.EqualTo(34f).Within(0.01f));

            Cleanup(instance);
        }

        [Test]
        public void DifferentBodies_BothStayOnTheCrown()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            var view = instance.GetComponent<FloatingTextView>();
            var style = AssetDatabase.LoadAssetAtPath<FloatingTextStyle>(DamageStylePath);
            var point = new Vector2(12f, 34f);

            view.Show(point, "12", style, new object());
            view.Show(point, "8", style, new object());

            AssertX(FindShown(instance, "12"), 12f);
            AssertX(FindShown(instance, "8"), 12f);

            Cleanup(instance);
        }

        [Test]
        public void SameBody_ReusesTheCrownAfterThatNumberFinishes()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            var view = instance.GetComponent<FloatingTextView>();
            var style = AssetDatabase.LoadAssetAtPath<FloatingTextStyle>(DamageStylePath);
            var body = new object();
            var point = new Vector2(12f, 34f);

            view.Show(point, "12", style, body);
            view.Show(point, "8", style, body);
            view.Complete(body, 0);
            view.Show(point, "5", style, body);

            Assert.That(FindShown(instance, "12", false), Is.Null);
            AssertX(FindShown(instance, "8"), 92f);
            AssertX(FindShown(instance, "5"), 12f);

            Cleanup(instance);
        }

        private static void AssertX(TMP_Text text, float x)
        {
            Assert.That(text.rectTransform.anchoredPosition.x, Is.EqualTo(x).Within(0.01f));
        }

        private static TMP_Text FindShown(GameObject root, string label, bool requireActive = true)
        {
            var texts = root.GetComponentsInChildren<TMP_Text>(true);
            for (var i = 0; i < texts.Length; i++)
            {
                var shown = texts[i].gameObject.activeInHierarchy;
                if (texts[i].text == label && shown == requireActive)
                {
                    return texts[i];
                }
            }

            if (requireActive)
            {
                Assert.Fail("No active label " + label);
            }

            return null;
        }

        private static void Cleanup(GameObject instance)
        {
            Tween.StopAll();
            Object.DestroyImmediate(instance);
        }
    }
}

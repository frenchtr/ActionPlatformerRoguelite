using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.BloodVignette;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class BloodVignettePrefabTests
    {
        private const string PrefabPath = "Assets/Runtime/UI/HUD/BloodVignette/BloodVignette.prefab";
        private const string HudPath = "Assets/Runtime/UI/HUD/HUD.prefab";
        private const string SpritePath = "Assets/Runtime/UI/HUD/BloodVignette/blood_vignette_by_7he1ndigo_dbn9k39.png";

        [Test]
        public void Image_UsesTheBloodSpriteAndDoesNotRaycast()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            var image = prefab.GetComponentInChildren<Image>(true);
            var rect = prefab.GetComponent<RectTransform>();

            Assert.That(image, Is.Not.Null);
            Assert.That(image.sprite, Is.SameAs(sprite));
            Assert.That(image.raycastTarget, Is.False);
            Assert.That(image.color.a, Is.EqualTo(0f));
            Assert.That(rect.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(rect.anchorMax, Is.EqualTo(Vector2.one));

            var view = prefab.GetComponent<BloodVignetteView>();
            var curve = new SerializedObject(view).FindProperty("alphaByHealth").animationCurveValue;
            Assert.That(BloodVignetteView.OpacityFor(0f, curve), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(BloodVignetteView.OpacityFor(1f, curve), Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void Vignette_DoesNotBlockClicks()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var image = prefab.GetComponentInChildren<Image>(true);
            var group = prefab.GetComponent<CanvasGroup>();

            Assert.That(image, Is.Not.Null);
            Assert.That(image.raycastTarget, Is.False);
            Assert.That(group, Is.Not.Null);
            Assert.That(group.blocksRaycasts, Is.False);
            Assert.That(group.interactable, Is.False);
            Assert.That(group.ignoreParentGroups, Is.True);
            Assert.That(group.alpha, Is.EqualTo(1f));
        }

        [Test]
        public void Hud_HostsTheVignetteBehindOtherWidgets()
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);

            Assert.That(hud.transform.childCount, Is.GreaterThan(0));
            Assert.That(hud.transform.GetChild(0).name, Is.EqualTo("BloodVignette"));
        }
    }
}

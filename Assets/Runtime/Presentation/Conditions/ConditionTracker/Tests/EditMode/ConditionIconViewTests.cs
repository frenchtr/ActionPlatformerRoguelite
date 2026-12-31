using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Conditions.ConditionTracker;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ConditionIconViewTests
    {
        private const string IconPrefabPath = "Assets/Runtime/Content/Conditions/ConditionTracker/ConditionIcon.prefab";
        private const string TrackerPrefabPath = "Assets/Runtime/Content/Conditions/ConditionTracker/ConditionTracker.prefab";

        [Test]
        public void IconPrefab_WiresArtTheTrackerDoesNotRebuild()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<ConditionIconView>(IconPrefabPath);
            Assert.IsNotNull(prefab);

            var serialized = new SerializedObject(prefab);
            var icon = (Image)serialized.FindProperty("icon").objectReferenceValue;
            var duration = (Image)serialized.FindProperty("duration").objectReferenceValue;
            var stack = (TMP_Text)serialized.FindProperty("stackCount").objectReferenceValue;

            Assert.IsNotNull(icon);
            Assert.IsNotNull(duration);
            Assert.IsNotNull(stack);
            Assert.AreEqual(Image.Type.Filled, duration.type);
            Assert.AreEqual(Image.FillMethod.Radial360, duration.fillMethod);
            Assert.AreEqual((int)Image.Origin360.Top, duration.fillOrigin);
            Assert.IsFalse(duration.fillClockwise);
            Assert.Greater(duration.color.a, 0f);
            Assert.Less(duration.color.a, 0.9f);
            Assert.AreEqual(new Vector2(36f, 36f), prefab.Rect.sizeDelta);
        }

        [Test]
        public void TrackerPrefab_AssignsTheIconPrefab()
        {
            var tracker = AssetDatabase.LoadAssetAtPath<ConditionTrackerView>(TrackerPrefabPath);
            Assert.IsNotNull(tracker);

            var serialized = new SerializedObject(tracker);
            var iconPrefab = serialized.FindProperty("iconPrefab").objectReferenceValue as ConditionIconView;
            Assert.IsNotNull(iconPrefab);
        }

        [Test]
        public void Present_SetsSpriteStackAndElapsedFill()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<ConditionIconView>(IconPrefabPath);
            var instance = Object.Instantiate(prefab);
            var texture = new Texture2D(4, 4);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            try
            {
                instance.Present(sprite, 4, 0.4f);

                var serialized = new SerializedObject(instance);
                var icon = (Image)serialized.FindProperty("icon").objectReferenceValue;
                var duration = (Image)serialized.FindProperty("duration").objectReferenceValue;
                var stack = (TMP_Text)serialized.FindProperty("stackCount").objectReferenceValue;

                Assert.AreEqual(sprite, icon.sprite);
                Assert.AreEqual(0.4f, duration.fillAmount, 0.0001f);
                Assert.AreEqual("4", stack.text);
            }
            finally
            {
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(instance.gameObject);
            }
        }

        [Test]
        public void Present_NullSprite_KeepsThePrefabIcon()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<ConditionIconView>(IconPrefabPath);
            var fallback = ((Image)new SerializedObject(prefab).FindProperty("icon").objectReferenceValue).sprite;
            var instance = Object.Instantiate(prefab);
            try
            {
                instance.Present(null, 1, 0f);
                var icon = (Image)new SerializedObject(instance).FindProperty("icon").objectReferenceValue;
                Assert.AreEqual(fallback, icon.sprite);
                Assert.IsTrue(icon.enabled);
            }
            finally
            {
                Object.DestroyImmediate(instance.gameObject);
            }
        }
    }
}

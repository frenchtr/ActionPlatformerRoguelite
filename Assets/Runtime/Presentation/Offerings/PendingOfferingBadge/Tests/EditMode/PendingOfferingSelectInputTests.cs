using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings.PendingOfferingBadge;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings.PendingOfferingBadge
{
    public class PendingOfferingSelectInputTests
    {
        [Test]
        public void BindActions_ShowsTheSelectBinding_AndFollowsTheDeviceInUse()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/InputSystem_Actions.inputactions");
            Assert.That(asset, Is.Not.Null);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            GameObject root = null;
            try
            {
                root = new GameObject(
                    "PendingOfferingBadge",
                    typeof(RectTransform),
                    typeof(PendingOfferingBadgeView),
                    typeof(PendingOfferingSelectInput));
                root.SetActive(false);

                var chip = new GameObject("BindingChip", typeof(RectTransform));
                chip.transform.SetParent(root.transform, false);
                var promptGo = new GameObject("BindingPrompt", typeof(RectTransform), typeof(TextMeshProUGUI));
                promptGo.transform.SetParent(chip.transform, false);
                var prompt = promptGo.GetComponent<TextMeshProUGUI>();

                var view = root.GetComponent<PendingOfferingBadgeView>();
                SetField(view, "bindingLabel", prompt);
                SetField(view, "bindingRoot", chip);

                var input = root.GetComponent<PendingOfferingSelectInput>();
                SetField(input, "actions", asset);
                SetField(input, "badgeView", view);

                Invoke(input, "BindActions");

                var formatted = InputBindingPrompt.Format(
                    asset.FindAction("Player/Select", false),
                    InputBindingPrompt.KeyboardMouseGroup);
                Assert.That(prompt.text, Is.EqualTo("<sprite name=\"tab\">"), "direct=" + formatted);
                Assert.That(chip.activeSelf, Is.True);

                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.up });
                InputSystem.Update();
                InvokeUpdate(input);

                Assert.That(prompt.text, Is.EqualTo("<sprite name=\"xwin\">"));
            }
            finally
            {
                if (keyboard != null && keyboard.added)
                {
                    InputSystem.RemoveDevice(keyboard);
                }

                if (pad != null && pad.added)
                {
                    InputSystem.RemoveDevice(pad);
                }

                if (root != null)
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        [Test]
        public void Prefab_WiresTheBindingChip()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Runtime/Content/Offerings/PendingOfferingBadge/PendingOfferingBadge.prefab");
            Assert.That(prefab, Is.Not.Null);

            var instance = Object.Instantiate(prefab);
            try
            {
                var prompt = instance.transform.Find("BindingChip/BindingPrompt").GetComponent<TMP_Text>();
                var view = instance.GetComponent<PendingOfferingBadgeView>();

                view.SetBindingPrompt("[Select]");

                Assert.That(prompt.text, Is.EqualTo("[Select]"));
                Assert.That(instance.transform.Find("BindingChip").gameObject.activeSelf, Is.True);

                view.SetBindingPrompt(string.Empty);

                Assert.That(instance.transform.Find("BindingChip").gameObject.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static void InvokeUpdate(PendingOfferingSelectInput input)
        {
            Invoke(input, "Update");
        }

        private static void Invoke(PendingOfferingSelectInput input, string methodName)
        {
            var method = typeof(PendingOfferingSelectInput).GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(input, null);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}

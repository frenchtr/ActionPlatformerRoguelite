using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings.PendingOfferingBadge;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings.PendingOfferingBadge
{
    public class InputBindingPromptTests
    {
        private readonly List<InputDevice> addedDevices = new List<InputDevice>();

        [TearDown]
        public void TearDown()
        {
            for (var i = 0; i < this.addedDevices.Count; i++)
            {
                if (this.addedDevices[i] != null && this.addedDevices[i].added)
                {
                    InputSystem.RemoveDevice(this.addedDevices[i]);
                }
            }

            this.addedDevices.Clear();
        }

        [Test]
        public void Format_PlayerSelect_UsesTabAndSelect()
        {
            var path = Path.GetFullPath(
                Path.Combine(UnityEngine.Application.dataPath, "InputSystem_Actions.inputactions"));
            var asset = InputActionAsset.FromJson(File.ReadAllText(path));
            var select = asset.FindAction("Player/Select", throwIfNotFound: true);

            try
            {
                var described = Describe(select);
                Assert.That(
                    InputBindingPrompt.Format(select, InputBindingPrompt.KeyboardMouseGroup),
                    Is.EqualTo("<sprite name=\"tab\">"),
                    described);
                Assert.That(
                    InputBindingPrompt.Format(select, InputBindingPrompt.GamepadGroup),
                    Is.EqualTo("<sprite name=\"xwin\">"));
                Assert.That(InputBindingPrompt.Format(select, "Missing"), Is.EqualTo(string.Empty));
                Assert.That(InputBindingPrompt.Format(null, InputBindingPrompt.KeyboardMouseGroup), Is.EqualTo(string.Empty));
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void NextGroup_DefaultsToKeyboard_UntilAGamepadIsUsed()
        {
            Assert.That(
                InputBindingPrompt.NextGroup(null, null, null, null),
                Is.EqualTo(InputBindingPrompt.KeyboardMouseGroup));

            var pad = this.Add<Gamepad>();
            Assert.That(
                InputBindingPrompt.NextGroup(null, pad, null, null),
                Is.EqualTo(InputBindingPrompt.GamepadGroup));
            Assert.That(InputBindingPrompt.IsActuated(pad), Is.False);

            var keyboard = this.Add<Keyboard>();
            Assert.That(
                InputBindingPrompt.NextGroup(null, pad, keyboard, null),
                Is.EqualTo(InputBindingPrompt.KeyboardMouseGroup));

            this.PressStick(pad);
            Assert.That(
                InputBindingPrompt.NextGroup(InputBindingPrompt.KeyboardMouseGroup, pad, keyboard, null),
                Is.EqualTo(InputBindingPrompt.GamepadGroup));

            this.Release(pad);
            this.PressKey(keyboard, Key.A);
            Assert.That(
                InputBindingPrompt.NextGroup(InputBindingPrompt.GamepadGroup, pad, keyboard, null),
                Is.EqualTo(InputBindingPrompt.KeyboardMouseGroup));
        }

        [Test]
        public void NextGroup_KeepsCurrentGroup_WhenNothingIsActuated()
        {
            var pad = this.Add<Gamepad>();
            Assert.That(
                InputBindingPrompt.NextGroup(InputBindingPrompt.GamepadGroup, pad, null, null),
                Is.EqualTo(InputBindingPrompt.GamepadGroup));
        }

        private static string Describe(InputAction action)
        {
            var text = string.Empty;
            var bindings = action.bindings;
            for (var i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                text += binding.path + " groups=" + binding.groups + "\n";
            }

            return text;
        }

        private T Add<T>() where T : InputDevice
        {
            var device = InputSystem.AddDevice<T>();
            this.addedDevices.Add(device);
            return device;
        }

        private void PressStick(Gamepad gamepad)
        {
            InputSystem.QueueStateEvent(gamepad, new GamepadState { leftStick = Vector2.up });
            InputSystem.Update();
        }

        private void Release(Gamepad gamepad)
        {
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            InputSystem.Update();
        }

        private void PressKey(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            InputSystem.Update();
        }
    }
}

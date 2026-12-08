using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Keyboard reads for the demo. The project uses the Input System only, where
    /// <see cref="Input.GetKey(KeyCode)"/> throws and stops the demo controller.
    /// </summary>
    internal static class DemoKeyboard
    {
        private static readonly Dictionary<KeyCode, Key?> Keys = new();

        public static bool GetKey(KeyCode key)
        {
            var control = Control(key);
            return control != null && control.isPressed;
        }

        public static bool GetKeyDown(KeyCode key)
        {
            var control = Control(key);
            return control != null && control.wasPressedThisFrame;
        }

        private static KeyControl Control(KeyCode keyCode)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || keyCode == KeyCode.None)
            {
                return null;
            }

            if (!Keys.TryGetValue(keyCode, out var key))
            {
                key = Enum.TryParse(ToKeyName(keyCode), out Key parsed) ? parsed : (Key?)null;
                Keys[keyCode] = key;
            }

            return key.HasValue ? keyboard[key.Value] : null;
        }

        private static string ToKeyName(KeyCode keyCode)
        {
            switch (keyCode)
            {
                case KeyCode.Alpha0: return "Digit0";
                case KeyCode.Alpha1: return "Digit1";
                case KeyCode.Alpha2: return "Digit2";
                case KeyCode.Alpha3: return "Digit3";
                case KeyCode.Alpha4: return "Digit4";
                case KeyCode.Alpha5: return "Digit5";
                case KeyCode.Alpha6: return "Digit6";
                case KeyCode.Alpha7: return "Digit7";
                case KeyCode.Alpha8: return "Digit8";
                case KeyCode.Alpha9: return "Digit9";
                case KeyCode.LeftControl: return "LeftCtrl";
                case KeyCode.RightControl: return "RightCtrl";
                case KeyCode.Return: return "Enter";
                case KeyCode.KeypadEnter: return "NumpadEnter";
                default:
                    var name = keyCode.ToString();
                    return name.StartsWith("Keypad", StringComparison.Ordinal)
                        ? "Numpad" + name.Substring("Keypad".Length)
                        : name;
            }
        }
    }
}

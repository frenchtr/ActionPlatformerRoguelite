using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.InputPrompts;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings.PendingOfferingBadge
{
    /// <summary>
    /// Short on-button label for one binding group, plus which group the player is using.
    /// </summary>
    public static class InputBindingPrompt
    {
        public const string KeyboardMouseGroup = "Keyboard&Mouse";

        public const string GamepadGroup = "Gamepad";

        private const float ActuationThreshold = 0.4f;

        public static string Format(InputAction action, string group)
        {
            if (action == null || string.IsNullOrEmpty(group))
            {
                return string.Empty;
            }

            var bindings = action.bindings;
            for (var i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (binding.isComposite || binding.isPartOfComposite)
                {
                    continue;
                }

                if (!GroupListContains(binding.groups, group))
                {
                    continue;
                }

                var glyph = InputPromptGlyphs.TagForPath(binding.effectivePath);
                if (!string.IsNullOrEmpty(glyph))
                {
                    return glyph;
                }

                var display = binding.ToDisplayString(
                    InputBinding.DisplayStringOptions.DontIncludeInteractions);
                if (string.IsNullOrEmpty(display))
                {
                    continue;
                }

                var separator = display.IndexOf('|');
                if (separator >= 0)
                {
                    display = display.Substring(0, separator);
                }

                var deviceSuffix = display.IndexOf(" [", System.StringComparison.Ordinal);
                if (deviceSuffix > 0)
                {
                    display = display.Substring(0, deviceSuffix);
                }

                display = display.Trim();
                if (display.Length == 0)
                {
                    continue;
                }

                if (display[0] == '[')
                {
                    return display;
                }

                return "[" + display + "]";
            }

            return string.Empty;
        }

        private static bool GroupListContains(string groups, string group)
        {
            if (string.IsNullOrEmpty(groups))
            {
                return false;
            }

            var start = 0;
            while (start <= groups.Length)
            {
                var end = groups.IndexOf(';', start);
                if (end < 0)
                {
                    end = groups.Length;
                }

                if (end - start == group.Length
                    && string.CompareOrdinal(groups, start, group, 0, group.Length) == 0)
                {
                    return true;
                }

                if (end >= groups.Length)
                {
                    break;
                }

                start = end + 1;
            }

            return false;
        }

        public static string DefaultGroup(Gamepad gamepad, Keyboard keyboard, Mouse mouse)
        {
            if (gamepad != null && keyboard == null && mouse == null)
            {
                return GamepadGroup;
            }

            return KeyboardMouseGroup;
        }

        /// <summary>
        /// Keeps <paramref name="current"/> until the other scheme is actually used.
        /// A resting pad does not hide the keyboard prompt.
        /// </summary>
        public static string NextGroup(string current, Gamepad gamepad, Keyboard keyboard, Mouse mouse)
        {
            var gamepadActuated = IsActuated(gamepad);
            var keyboardActuated = IsKeyboardMouseActuated(keyboard, mouse);

            if (gamepadActuated && !keyboardActuated)
            {
                return GamepadGroup;
            }

            if (keyboardActuated && !gamepadActuated)
            {
                return KeyboardMouseGroup;
            }

            if (!string.IsNullOrEmpty(current))
            {
                return current;
            }

            return DefaultGroup(gamepad, keyboard, mouse);
        }

        public static bool IsActuated(Gamepad gamepad)
        {
            if (gamepad == null)
            {
                return false;
            }

            foreach (var control in gamepad.allControls)
            {
                if (control is ButtonControl && control.IsActuated(ActuationThreshold))
                {
                    return true;
                }

                if (control is StickControl stick && stick.IsActuated(ActuationThreshold))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsKeyboardMouseActuated(Keyboard keyboard, Mouse mouse)
        {
            if (keyboard != null && keyboard.anyKey.isPressed)
            {
                return true;
            }

            if (mouse == null)
            {
                return false;
            }

            return mouse.leftButton.isPressed
                || mouse.rightButton.isPressed
                || mouse.middleButton.isPressed
                || mouse.forwardButton.isPressed
                || mouse.backButton.isPressed
                || mouse.scroll.ReadValue().sqrMagnitude > 0.01f;
        }
    }
}

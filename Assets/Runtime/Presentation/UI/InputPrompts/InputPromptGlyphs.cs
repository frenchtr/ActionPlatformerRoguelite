using System;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.InputPrompts
{
    /// <summary>
    /// Maps an Input System binding path to a TextMesh Pro sprite tag from the
    /// input-icon sheet. Control paths follow the Rebinding UI sample: a generic
    /// gamepad uses the Xbox glyphs, DualShock uses PlayStation, and Switch uses
    /// Nintendo. Keyboard and mouse paths use the matching key or button glyph.
    /// </summary>
    public static class InputPromptGlyphs
    {
        public static string TagForPath(string bindingPath)
        {
            if (string.IsNullOrEmpty(bindingPath))
            {
                return string.Empty;
            }

            var layout = InputControlPath.TryGetDeviceLayout(bindingPath);
            var control = ControlPath(bindingPath);
            var sprite = SpriteName(layout, control);
            if (string.IsNullOrEmpty(sprite))
            {
                return string.Empty;
            }

            return "<sprite name=\"" + sprite + "\">";
        }

        private static string ControlPath(string bindingPath)
        {
            var deviceEnd = bindingPath.IndexOf('>');
            if (deviceEnd < 0 || deviceEnd + 1 >= bindingPath.Length || bindingPath[deviceEnd + 1] != '/')
            {
                return bindingPath;
            }

            return bindingPath.Substring(deviceEnd + 2);
        }

        private static string SpriteName(string layout, string control)
        {
            if (string.IsNullOrEmpty(layout) || string.IsNullOrEmpty(control))
            {
                return null;
            }

            if (InputSystem.IsFirstLayoutBasedOnSecond(layout, "DualShockGamepad"))
            {
                return PlayStationSprite(control) ?? GamepadSprite(control);
            }

            if (IsSwitchLayout(layout))
            {
                return SwitchSprite(control) ?? GamepadSprite(control);
            }

            if (InputSystem.IsFirstLayoutBasedOnSecond(layout, "Gamepad"))
            {
                return XboxSprite(control) ?? GamepadSprite(control);
            }

            if (InputSystem.IsFirstLayoutBasedOnSecond(layout, "Keyboard"))
            {
                return KeyboardSprite(control);
            }

            if (InputSystem.IsFirstLayoutBasedOnSecond(layout, "Mouse"))
            {
                return MouseSprite(control);
            }

            return null;
        }

        private static bool IsSwitchLayout(string layout)
        {
            if (InputSystem.IsFirstLayoutBasedOnSecond(layout, "SwitchProControllerHID"))
            {
                return true;
            }

            return layout.StartsWith("NPad", StringComparison.Ordinal);
        }

        private static string XboxSprite(string control)
        {
            switch (control)
            {
                case "buttonSouth": return "xa";
                case "buttonEast": return "xb";
                case "buttonWest": return "xx";
                case "buttonNorth": return "xy";
                case "start": return "xmenu";
                case "select": return "xwin";
                default: return null;
            }
        }

        private static string PlayStationSprite(string control)
        {
            switch (control)
            {
                case "buttonSouth": return "px";
                case "buttonEast": return "po";
                case "buttonWest": return "ps";
                case "buttonNorth": return "pt";
                case "start": return "pmenu";
                case "select": return "pshare";
                default: return null;
            }
        }

        private static string SwitchSprite(string control)
        {
            switch (control)
            {
                case "buttonSouth": return "nb";
                case "buttonEast": return "na";
                case "buttonWest": return "ny";
                case "buttonNorth": return "nx";
                case "start": return "n+";
                case "select": return "n-";
                default: return null;
            }
        }

        private static string GamepadSprite(string control)
        {
            switch (control)
            {
                case "leftTrigger":
                case "leftTriggerButton":
                    return "lt";
                case "rightTrigger":
                case "rightTriggerButton":
                    return "rt";
                case "leftShoulder": return "lb";
                case "rightShoulder": return "rb";
                case "dpad": return "dpad";
                case "dpad/up": return "du";
                case "dpad/down": return "dd";
                case "dpad/left": return "dl";
                case "dpad/right": return "dr";
                case "leftStick": return "jl";
                case "rightStick": return "jr";
                case "leftStickPress": return "jlclick";
                case "rightStickPress": return "jrclick";
                default: return null;
            }
        }

        private static string KeyboardSprite(string control)
        {
            switch (control)
            {
                case "escape": return "esc";
                case "leftArrow": return "kl";
                case "rightArrow": return "kr";
                case "upArrow": return "ku";
                case "downArrow": return "kd";
                case "leftShift":
                case "rightShift":
                    return "shift";
                case "leftCtrl":
                case "rightCtrl":
                    return "ctrl";
                case "leftAlt":
                case "rightAlt":
                    return "alt";
                case "leftMeta":
                case "rightMeta":
                    return "win";
                case "enter":
                case "numpadEnter":
                    return "enter";
                case "delete": return "del";
                case "capsLock": return "capslock";
                case "numLock": return "numlock";
                case "printScreen": return "prtscrn";
                case "insert": return "ins";
                case "pageUp": return "pageup";
                case "pageDown": return "pagedown";
                case "backquote": return "~";
                case "leftBracket": return "[";
                case "rightBracket": return "]";
                case "semicolon": return ";";
                case "minus": return "-";
                case "space":
                case "tab":
                case "backspace":
                case "home":
                case "end":
                case "slash":
                case "quote":
                    return control;
                default:
                    return DirectKeySprite(control);
            }
        }

        private static string DirectKeySprite(string control)
        {
            if (control.Length == 1)
            {
                var character = control[0];
                if ((character >= 'a' && character <= 'z') || (character >= '0' && character <= '9'))
                {
                    return control;
                }
            }

            if (control.Length == 2 && control[0] == 'f' && control[1] >= '1' && control[1] <= '9')
            {
                return control;
            }

            if (control == "f10" || control == "f11" || control == "f12")
            {
                return control;
            }

            return null;
        }

        private static string MouseSprite(string control)
        {
            switch (control)
            {
                case "leftButton": return "ml";
                case "rightButton": return "mr";
                case "middleButton": return "mm";
                default: return null;
            }
        }
    }
}

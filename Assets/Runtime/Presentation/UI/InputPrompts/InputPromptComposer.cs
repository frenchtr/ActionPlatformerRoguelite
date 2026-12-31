using System.Text;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.InputPrompts
{
    /// <summary>
    /// Turns one or more actions into a single prompt line. Concrete paths use the
    /// icon sheet. <c>*/{Submit}</c> style bindings resolve to the control that
    /// carries that usage on the keyboard or gamepad. Vector actions with no single
    /// glyph use the first up and down parts.
    /// </summary>
    public static class InputPromptComposer
    {
        public static string Glyph(InputActionAsset asset, string actionName, string group, bool vertical)
        {
            if (asset == null || string.IsNullOrEmpty(actionName) || string.IsNullOrEmpty(group))
            {
                return string.Empty;
            }

            var action = asset.FindAction(actionName, throwIfNotFound: false);
            return Glyph(action, group, vertical);
        }

        public static string Glyph(InputAction action, string group, bool vertical)
        {
            if (action == null || string.IsNullOrEmpty(group))
            {
                return string.Empty;
            }

            var single = FirstConcreteGlyph(action, group);
            if (!string.IsNullOrEmpty(single))
            {
                return single;
            }

            if (!vertical)
            {
                return string.Empty;
            }

            var up = FirstPartGlyph(action, group, "up");
            var down = FirstPartGlyph(action, group, "down");
            if (string.IsNullOrEmpty(up) && string.IsNullOrEmpty(down))
            {
                return string.Empty;
            }

            return up + down;
        }

        public static string Line(InputActionAsset asset, string group, PromptSlot[] slots, bool glyphFirst)
        {
            if (slots == null || slots.Length == 0)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                var glyph = Glyph(asset, slot.action, group, slot.vertical);
                var caption = slot.caption ?? string.Empty;
                string piece;
                if (string.IsNullOrEmpty(glyph))
                {
                    piece = caption;
                }
                else if (string.IsNullOrEmpty(caption))
                {
                    piece = glyph;
                }
                else if (glyphFirst)
                {
                    piece = glyph + "  " + caption;
                }
                else
                {
                    piece = caption + "  " + glyph;
                }

                if (piece.Length == 0)
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.Append("    ");
                }

                builder.Append(piece);
            }

            return builder.ToString();
        }

        private static string FirstConcreteGlyph(InputAction action, string group)
        {
            var bindings = action.bindings;
            for (var i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (binding.isComposite || binding.isPartOfComposite)
                {
                    continue;
                }

                if (!GroupContains(binding.groups, group))
                {
                    continue;
                }

                var glyph = GlyphForPath(binding.effectivePath, group);
                if (!string.IsNullOrEmpty(glyph))
                {
                    return glyph;
                }
            }

            return string.Empty;
        }

        private static string FirstPartGlyph(InputAction action, string group, string partName)
        {
            var bindings = action.bindings;
            for (var i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (!binding.isPartOfComposite || binding.name != partName)
                {
                    continue;
                }

                if (!GroupContains(binding.groups, group))
                {
                    continue;
                }

                var glyph = GlyphForPath(binding.effectivePath, group);
                if (!string.IsNullOrEmpty(glyph))
                {
                    return glyph;
                }
            }

            return string.Empty;
        }

        private static string GlyphForPath(string path, string group)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            if (TryReadUsage(path, out var usage))
            {
                return GlyphForUsage(usage, group);
            }

            return InputPromptGlyphs.TagForPath(path);
        }

        private static bool TryReadUsage(string path, out string usage)
        {
            var open = path.IndexOf('{');
            var close = path.IndexOf('}');
            if (open < 0 || close <= open + 1)
            {
                usage = null;
                return false;
            }

            usage = path.Substring(open + 1, close - open - 1);
            return usage.Length > 0;
        }

        private static string GlyphForUsage(string usage, string group)
        {
            var layoutName = group == "Gamepad" ? "Gamepad" : "Keyboard";
            var layout = InputSystem.LoadLayout(layoutName);
            if (layout == null)
            {
                return string.Empty;
            }

            foreach (var control in layout.controls)
            {
                if (control.isModifyingExistingControl)
                {
                    continue;
                }

                var usages = control.usages;
                for (var i = 0; i < usages.Count; i++)
                {
                    if (usages[i].ToString() != usage)
                    {
                        continue;
                    }

                    var tag = InputPromptGlyphs.TagForPath("<" + layoutName + ">/" + control.name);
                    if (!string.IsNullOrEmpty(tag))
                    {
                        return tag;
                    }
                }
            }

            return string.Empty;
        }

        private static bool GroupContains(string groups, string group)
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
    }
}

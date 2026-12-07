using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Style
{
    /// <summary>
    /// Shared colors for conversation-style panels: the event dialog and the hub meta shop.
    /// </summary>
    public static class DialogChromePalette
    {
        public static readonly Color Panel = Hex(0x14, 0x11, 0x0E, 0.98f);

        public static readonly Color Ember = Hex(0xE0, 0x8A, 0x45, 1f);

        public static readonly Color EmberDeep = Hex(0x6E, 0x3A, 0x1C, 1f);

        public static readonly Color Ink = Hex(0xF4, 0xE7, 0xD4, 1f);

        public static readonly Color InkDim = Hex(0xB7, 0xA8, 0x94, 1f);

        public static readonly Color Option = Hex(0x1C, 0x18, 0x14, 1f);

        public static readonly Color OptionHover = Hex(0x2A, 0x21, 0x1B, 1f);

        public static readonly Color OptionSelected = Hex(0x3A, 0x24, 0x16, 1f);

        public static readonly Color Hairline = Hex(0x4A, 0x38, 0x2C, 1f);

        public static readonly Color Dimmer = Hex(0x07, 0x08, 0x0C, 0.45f);

        private static Color Hex(byte red, byte green, byte blue, float alpha)
        {
            return new Color(red / 255f, green / 255f, blue / 255f, alpha);
        }
    }
}

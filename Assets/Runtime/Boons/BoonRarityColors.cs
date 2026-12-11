using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
{
    public static class BoonRarityColors
    {
        public static Color For(BoonRarity rarity)
        {
            return rarity switch
            {
                BoonRarity.Uncommon => Hex(0x3D, 0xDC, 0x6E),
                BoonRarity.Rare => Hex(0x4C, 0x9F, 0xFF),
                BoonRarity.Epic => Hex(0xB0, 0x6C, 0xFF),
                BoonRarity.Legendary => Hex(0xF5, 0xA6, 0x23),
                _ => Hex(0xF2, 0xF2, 0xF2),
            };
        }

        public static string Label(BoonRarity rarity, int rank, int rankCap)
        {
            var name = rarity.ToString();
            var shown = rank < 1 ? 1 : rank;
            if (rankCap <= 0)
            {
                return shown > 1 ? name + " " + shown : name;
            }

            return name + " " + shown + "/" + rankCap;
        }

        private static Color Hex(byte red, byte green, byte blue)
        {
            return new Color(red / 255f, green / 255f, blue / 255f, 1f);
        }
    }
}

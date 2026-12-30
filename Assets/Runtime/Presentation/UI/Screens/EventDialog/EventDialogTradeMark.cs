using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog
{
    /// <summary>
    /// A pair of opposing arrows, the mark between the two boons.
    /// </summary>
    public static class EventDialogTradeMark
    {
        private const int Size = 96;

        private static Sprite sprite;

        public static Sprite Sprite
        {
            get
            {
                if (sprite == null)
                {
                    sprite = Create();
                }

                return sprite;
            }
        }

        private static Sprite Create()
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "EventDialogTradeMark",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color[Size * Size];
            var clear = new Color(0f, 0f, 0f, 0f);
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = clear;
            }

            var ink = EventDialogPalette.Ember;
            DrawArrow(pixels, 62, pointRight: true, ink);
            DrawArrow(pixels, 28, pointRight: false, ink);
            texture.SetPixels(pixels);
            texture.Apply();
            var created = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            created.hideFlags = HideFlags.HideAndDontSave;
            return created;
        }

        private static void DrawArrow(Color[] pixels, int centerY, bool pointRight, Color ink)
        {
            const int thickness = 8;
            var shaftStart = pointRight ? 16 : 36;
            var shaftEnd = pointRight ? 62 : 80;
            for (var y = centerY - (thickness / 2); y < centerY + (thickness / 2); y++)
            {
                for (var x = shaftStart; x < shaftEnd; x++)
                {
                    Stamp(pixels, x, y, ink);
                }
            }

            var tip = pointRight ? 84 : 12;
            var baseX = pointRight ? 58 : 38;
            for (var row = -16; row <= 16; row++)
            {
                var span = 16 - Mathf.Abs(row);
                var y = centerY + row;
                if (pointRight)
                {
                    for (var x = baseX; x < baseX + span && x < tip; x++)
                    {
                        Stamp(pixels, x, y, ink);
                    }
                }
                else
                {
                    for (var x = baseX; x > baseX - span && x > tip; x--)
                    {
                        Stamp(pixels, x, y, ink);
                    }
                }
            }
        }

        private static void Stamp(Color[] pixels, int x, int y, Color ink)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size)
            {
                return;
            }

            pixels[(y * Size) + x] = ink;
        }
    }
}

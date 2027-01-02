using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Tooltips
{
    /// <summary>
    /// Places a Tooltip beside an anchor and keeps it inside the canvas.
    /// </summary>
    public static class TooltipPlacement
    {
        public const float Gap = 8f;

        public const float Margin = 12f;

        public static Vector2 Place(
            Rect canvas,
            Rect anchor,
            Vector2 tooltipSize,
            float gap = Gap,
            float margin = Margin)
        {
            var width = Mathf.Max(1f, tooltipSize.x);
            var height = Mathf.Max(1f, tooltipSize.y);
            var placeBelow = anchor.width > width;
            float x;
            float y;
            if (placeBelow)
            {
                x = anchor.xMin;
                y = anchor.yMin - gap;
                if (y - height < canvas.yMin + margin)
                {
                    y = anchor.yMax + gap + height;
                }
            }
            else
            {
                x = anchor.xMax + gap;
                if (x + width > canvas.xMax - margin)
                {
                    x = anchor.xMin - gap - width;
                }

                y = anchor.yMax;
                if (y - height < canvas.yMin + margin)
                {
                    y = anchor.yMin + height;
                }
            }

            var minX = canvas.xMin + margin;
            var maxX = canvas.xMax - margin - width;
            var minY = canvas.yMin + margin + height;
            var maxY = canvas.yMax - margin;
            if (maxX < minX)
            {
                x = canvas.center.x - (width * 0.5f);
            }
            else
            {
                x = Mathf.Clamp(x, minX, maxX);
            }

            if (maxY < minY)
            {
                y = canvas.center.y + (height * 0.5f);
            }
            else
            {
                y = Mathf.Clamp(y, minY, maxY);
            }

            return new Vector2(x, y);
        }
    }
}

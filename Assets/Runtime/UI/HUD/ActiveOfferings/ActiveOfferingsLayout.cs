using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ActiveOfferings
{
    public static class ActiveOfferingsLayout
    {
        public readonly struct Placement
        {
            public Placement(int row, int column)
            {
                this.Row = row;
                this.Column = column;
            }

            public int Row { get; }

            public int Column { get; }
        }

        public static int SlotsPerRow(float rowWidth, float iconSize, float spacing)
        {
            var stride = iconSize + spacing;
            if (stride <= 0f || rowWidth <= 0f)
            {
                return 1;
            }

            return Mathf.Max(1, Mathf.FloorToInt(rowWidth / stride));
        }

        public static Placement Place(int index, int slotsPerRow)
        {
            var rowSize = Mathf.Max(1, slotsPerRow);
            var safeIndex = Mathf.Max(0, index);
            return new Placement(safeIndex / rowSize, safeIndex % rowSize);
        }

        public static float BandHeight(int count, int slotsPerRow, float iconSize, float spacing)
        {
            if (count <= 0)
            {
                return 0f;
            }

            var rows = ((count - 1) / Mathf.Max(1, slotsPerRow)) + 1;
            return (rows * iconSize) + ((rows - 1) * spacing);
        }
    }
}

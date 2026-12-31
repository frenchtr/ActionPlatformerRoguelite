using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Conditions.ConditionTracker
{
    public static class ConditionTrackerLayout
    {
        public readonly struct Placement
        {
            public Placement(int row, int columnFromOuter)
            {
                this.Row = row;
                this.ColumnFromOuter = columnFromOuter;
            }

            public int Row { get; }

            public int ColumnFromOuter { get; }
        }

        public static int SlotsPerRow(float columnWidth, float iconSize, float spacing)
        {
            var stride = iconSize + spacing;
            if (stride <= 0f || columnWidth <= 0f)
            {
                return 1;
            }

            return Mathf.Max(1, Mathf.FloorToInt(columnWidth / stride));
        }

        public static Placement Place(int index, int slotsPerRow)
        {
            var rowSize = Mathf.Max(1, slotsPerRow);
            var safeIndex = Mathf.Max(0, index);
            return new Placement(safeIndex / rowSize, safeIndex % rowSize);
        }
    }
}

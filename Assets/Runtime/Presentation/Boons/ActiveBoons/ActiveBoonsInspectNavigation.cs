namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.ActiveBoons
{
    /// <summary>
    /// Grid steps for Active Boons inspect. Edges stop; they do not wrap.
    /// </summary>
    public static class ActiveBoonsInspectNavigation
    {
        public static int Move(int index, int count, int slotsPerRow, int dx, int dy)
        {
            if (count <= 0)
            {
                return -1;
            }

            var rowSize = slotsPerRow < 1 ? 1 : slotsPerRow;
            var current = index < 0 ? 0 : index;
            if (current >= count)
            {
                current = count - 1;
            }

            var row = current / rowSize;
            var column = current % rowSize;
            if (dx < 0 && column > 0)
            {
                return current - 1;
            }

            if (dx > 0 && column + 1 < rowSize && current + 1 < count)
            {
                return current + 1;
            }

            if (dy > 0 && row > 0)
            {
                var next = current - rowSize;
                return next >= 0 ? next : current;
            }

            if (dy < 0)
            {
                var next = current + rowSize;
                if (next < count)
                {
                    return next;
                }
            }

            return current;
        }
    }
}

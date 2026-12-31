using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RemainingEnemyIndicator
{
    /// <summary>
    /// Where the arrow tip sits on the canvas, and how far to spin local +Y so it points outward.
    /// </summary>
    public readonly struct IndicatorPlacement
    {
        public IndicatorPlacement(bool hasPlacement, Vector2 anchoredPosition, float rotationZ)
        {
            this.HasPlacement = hasPlacement;
            this.AnchoredPosition = anchoredPosition;
            this.RotationZ = rotationZ;
        }

        public bool HasPlacement { get; }

        public Vector2 AnchoredPosition { get; }

        public float RotationZ { get; }

        public static IndicatorPlacement None => new(false, Vector2.zero, 0f);
    }

    /// <summary>
    /// Clamps a canvas-center ray onto the screen edge, inset by padding.
    /// The arrow's local +Y is outward. Rotation is <c>-Atan2(dir.x, dir.y)</c> degrees.
    /// The count badge stays on the inward side of that arrow and is not rotated.
    /// </summary>
    public static class RemainingEnemyIndicatorLayout
    {
        private const float DirectionEpsilon = 0.0001f;

        public static IndicatorPlacement Place(Vector2 targetFromCenter, Vector2 canvasSize, float padding)
        {
            if (targetFromCenter.sqrMagnitude <= DirectionEpsilon * DirectionEpsilon)
            {
                return IndicatorPlacement.None;
            }

            if (padding < 0f)
            {
                padding = 0f;
            }

            var half = canvasSize * 0.5f;
            var insetX = half.x - padding;
            var insetY = half.y - padding;
            if (insetX < 0f)
            {
                insetX = 0f;
            }

            if (insetY < 0f)
            {
                insetY = 0f;
            }

            var absX = Mathf.Abs(targetFromCenter.x);
            var absY = Mathf.Abs(targetFromCenter.y);
            var tX = absX > DirectionEpsilon ? insetX / absX : float.PositiveInfinity;
            var tY = absY > DirectionEpsilon ? insetY / absY : float.PositiveInfinity;
            var t = Mathf.Min(tX, tY);
            if (float.IsInfinity(t))
            {
                return IndicatorPlacement.None;
            }

            var rotationZ = -Mathf.Atan2(targetFromCenter.x, targetFromCenter.y) * Mathf.Rad2Deg;
            return new IndicatorPlacement(true, targetFromCenter * t, rotationZ);
        }

        public static Vector2 InwardDirection(float rotationZ)
        {
            var radians = rotationZ * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
        }

        public static Vector2 InwardOffset(float rotationZ, float distance)
        {
            return InwardDirection(rotationZ) * distance;
        }

        /// <summary>
        /// Badge center in the marker's anchor space. The arrow pivot and the unrotated
        /// base-center offset are in that same space. <paramref name="gap"/> is how far
        /// the badge sits inward of the base center, along the aim.
        /// </summary>
        public static Vector2 BadgeAnchoredPosition(
            Vector2 arrowPivot,
            Vector2 baseFromPivot,
            float rotationZ,
            float gap)
        {
            var radians = rotationZ * Mathf.Deg2Rad;
            var cos = Mathf.Cos(radians);
            var sin = Mathf.Sin(radians);
            var rotatedBase = new Vector2(
                baseFromPivot.x * cos - baseFromPivot.y * sin,
                baseFromPivot.x * sin + baseFromPivot.y * cos);
            return arrowPivot + rotatedBase + InwardDirection(rotationZ) * gap;
        }
    }
}

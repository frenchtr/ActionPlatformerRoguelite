using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies
{
    /// <summary>
    /// Pure patrol logic: walk left/right between bounds around an origin.
    /// </summary>
    public sealed class PatrolMovement
    {
        public int FacingSign { get; private set; } = 1;

        public PatrolMovement(int initialFacingSign = 1)
        {
            this.FacingSign = initialFacingSign >= 0 ? 1 : -1;
        }

        public void Tick(float positionX, float originX, float halfWidth)
        {
            var clampedHalfWidth = Mathf.Max(0f, halfWidth);
            if (positionX >= originX + clampedHalfWidth)
            {
                this.FacingSign = -1;
            }
            else if (positionX <= originX - clampedHalfWidth)
            {
                this.FacingSign = 1;
            }
        }
    }
}

using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
{
    /// <summary>
    /// Holds a facing change until the turnaround duration elapses. Duration 0 snaps.
    /// </summary>
    public sealed class CharacterTurnaround
    {
        private int turnTarget = 1;

        public int FacingSign { get; private set; } = 1;

        public int DesiredSign { get; private set; } = 1;

        public bool IsTurning { get; private set; }

        public float Elapsed { get; private set; }

        public float Duration { get; set; }

        /// <summary>
        /// True when the body should play TurnLeft180. Facing right, a reverse is a left turn.
        /// </summary>
        public bool TurnLeft { get; private set; }

        public float NormalizedTime
        {
            get
            {
                if (!this.IsTurning || this.Duration <= 0f)
                {
                    return 1f;
                }

                return Mathf.Clamp01(this.Elapsed / this.Duration);
            }
        }

        public void Snap(int sign)
        {
            if (sign == 0)
            {
                return;
            }

            var next = sign > 0 ? 1 : -1;
            this.FacingSign = next;
            this.DesiredSign = next;
            this.turnTarget = next;
            this.IsTurning = false;
            this.Elapsed = 0f;
            this.TurnLeft = false;
        }

        public void Request(int sign)
        {
            if (sign == 0)
            {
                return;
            }

            var next = sign > 0 ? 1 : -1;
            this.DesiredSign = next;
            if (this.Duration <= 0f)
            {
                this.Snap(next);
                return;
            }

            if (next == this.FacingSign)
            {
                this.IsTurning = false;
                this.Elapsed = 0f;
                this.turnTarget = next;
                this.TurnLeft = false;
                return;
            }

            if (this.IsTurning && this.turnTarget == next)
            {
                return;
            }

            this.IsTurning = true;
            this.Elapsed = 0f;
            this.turnTarget = next;
            this.TurnLeft = this.FacingSign > 0;
        }

        /// <summary>
        /// Advances the turn. Returns true on the frame facing commits to the new sign.
        /// </summary>
        public bool Tick(float deltaTime)
        {
            if (!this.IsTurning)
            {
                return false;
            }

            this.Elapsed += Mathf.Max(0f, deltaTime);
            if (this.Elapsed + 0.0001f < this.Duration)
            {
                return false;
            }

            this.FacingSign = this.turnTarget;
            this.DesiredSign = this.turnTarget;
            this.IsTurning = false;
            this.Elapsed = 0f;
            return true;
        }

        /// <summary>
        /// Yaw around character up. Clip turns hold the start facing so the pose can rotate the body.
        /// </summary>
        public float VisualYaw(bool clipOwnsTurn)
        {
            if (!this.IsTurning)
            {
                return CharacterAnimationPose.VisualYaw(this.FacingSign);
            }

            if (clipOwnsTurn)
            {
                return CharacterAnimationPose.VisualYaw(this.FacingSign);
            }

            var from = Quaternion.Euler(0f, CharacterAnimationPose.VisualYaw(this.FacingSign), 0f);
            var to = Quaternion.Euler(0f, CharacterAnimationPose.VisualYaw(this.turnTarget), 0f);
            return Quaternion.Slerp(from, to, this.NormalizedTime).eulerAngles.y;
        }
    }
}

using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Feeds AI locomotion commands and facing requests into <see cref="CharacterMovementController"/>.
    /// Optional <see cref="FaceFlipDelaySeconds"/> holds a facing reverse so backstabs stay possible.
    /// </summary>
    public sealed class AICommandBridge : CharacterCommandSource
    {
        [SerializeField]
        private CharacterMovementController movementController;

        [SerializeField]
        [Min(0f)]
        [Tooltip("Seconds to wait before applying a facing reverse. Same-sign requests apply immediately. Default 0 keeps existing enemies snappy.")]
        private float faceFlipDelaySeconds;

        private float moveX;
        private bool jumpDownPending;
        private bool jumpHeld;
        private int pendingFacingSign;
        private float flipWaitRemaining;

        public int FacingSign => this.Movement != null ? this.Movement.FacingSign : 1;

        public float CurrentMoveX => this.moveX;

        /// <summary>
        /// Delay before a facing reverse applies. Zero means immediate (default for all existing enemies).
        /// </summary>
        public float FaceFlipDelaySeconds
        {
            get => this.faceFlipDelaySeconds;
            set => this.faceFlipDelaySeconds = Mathf.Max(0f, value);
        }

        private CharacterMovementController Movement
        {
            get
            {
                if (this.movementController == null)
                {
                    this.movementController = this.GetComponent<CharacterMovementController>();
                }

                return this.movementController;
            }
        }

        private void Awake()
        {
            _ = this.Movement;
        }

        private void OnDisable()
        {
            this.moveX = 0f;
            this.jumpDownPending = false;
            this.jumpHeld = false;
            this.ClearPendingFacing();
        }

        private void Update()
        {
            this.TickFacing(Time.deltaTime);
        }

        public void RequestJump()
        {
            this.jumpDownPending = true;
            this.jumpHeld = true;
        }

        public void ReleaseJump()
        {
            this.jumpDownPending = false;
            this.jumpHeld = false;
        }

        public void SetMoveX(float x)
        {
            this.moveX = Mathf.Clamp(x, -1f, 1f);
        }

        public void Stop()
        {
            this.moveX = 0f;
        }

        public void FaceDirection(int sign)
        {
            if (sign == 0)
            {
                return;
            }

            var desired = sign > 0 ? 1 : -1;
            if (desired == this.FacingSign)
            {
                this.ClearPendingFacing();
                this.ApplyFacing(desired);
                return;
            }

            if (this.faceFlipDelaySeconds <= 0f)
            {
                this.ClearPendingFacing();
                this.ApplyFacing(desired);
                return;
            }

            if (this.pendingFacingSign != desired)
            {
                this.pendingFacingSign = desired;
                this.flipWaitRemaining = this.faceFlipDelaySeconds;
            }
        }

        /// <summary>
        /// Advances a pending facing reverse. EditMode tests call this because <see cref="Update"/> does not run.
        /// </summary>
        public void TickFacing(float deltaTime)
        {
            if (this.pendingFacingSign == 0)
            {
                return;
            }

            this.flipWaitRemaining -= Mathf.Max(0f, deltaTime);
            if (this.flipWaitRemaining > 0f)
            {
                return;
            }

            this.ApplyFacing(this.pendingFacingSign);
            this.ClearPendingFacing();
        }

        public void FaceX(float targetX)
        {
            var deltaX = targetX - this.transform.position.x;
            if (Mathf.Abs(deltaX) > 0.001f)
            {
                this.FaceDirection(deltaX > 0f ? 1 : -1);
            }
        }

        public void FaceTarget(Transform target)
        {
            if (target != null)
            {
                this.FaceX(target.position.x);
            }
        }

        protected override CharacterCommand OnConsume()
        {
            var jumpDown = this.jumpDownPending;
            this.jumpDownPending = false;
            return new CharacterCommand
            {
                MoveX = this.moveX,
                JumpDown = jumpDown,
                JumpHeld = this.jumpHeld,
            };
        }

        private void ApplyFacing(int sign)
        {
            var movement = this.Movement;
            if (movement != null)
            {
                movement.SetFacingSign(sign > 0 ? 1 : -1);
            }
        }

        private void ClearPendingFacing()
        {
            this.pendingFacingSign = 0;
            this.flipWaitRemaining = 0f;
        }
    }
}

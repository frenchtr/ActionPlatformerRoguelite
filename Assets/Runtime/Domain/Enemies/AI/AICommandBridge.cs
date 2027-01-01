using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Feeds AI locomotion commands and facing requests into <see cref="CharacterMovementController"/>.
    /// </summary>
    public sealed class AICommandBridge : CharacterCommandSource
    {
        [SerializeField]
        private CharacterMovementController movementController;

        private float moveX;
        private bool jumpDownPending;
        private bool jumpHeld;

        public int FacingSign => this.movementController != null ? this.movementController.FacingSign : 1;

        public bool IsTurning => this.movementController != null && this.movementController.IsTurning;

        public float CurrentMoveX => this.moveX;

        private void Awake()
        {
            if (this.movementController == null)
            {
                this.movementController = this.GetComponent<CharacterMovementController>();
            }
        }

        private void OnDisable()
        {
            this.moveX = 0f;
            this.jumpDownPending = false;
            this.jumpHeld = false;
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

            if (this.movementController != null)
            {
                this.movementController.SetFacingSign(sign > 0 ? 1 : -1);
            }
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
            if (EnemyActionGate.IsBlocked(this.gameObject))
            {
                this.moveX = 0f;
                this.jumpDownPending = false;
                this.jumpHeld = false;
                return default;
            }

            var jumpDown = this.jumpDownPending;
            this.jumpDownPending = false;
            return new CharacterCommand
            {
                MoveX = this.moveX,
                JumpDown = jumpDown,
                JumpHeld = this.jumpHeld,
            };
        }
    }
}

using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
{
    /// <summary>
    /// Lives on the Animator object. Consumes turn root motion as yaw only and
    /// leaves the visual where the motor placed it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TurnRootMotionDriver : MonoBehaviour
    {
        private CharacterAnimator character;
        private Animator animator;
        private Vector3 restLocalPosition;
        private bool restCached;

        public void Bind(CharacterAnimator owner)
        {
            this.character = owner;
            this.animator = this.GetComponent<Animator>();
            this.CacheRestPose();
        }

        private void Awake()
        {
            this.animator = this.GetComponent<Animator>();
            this.CacheRestPose();
        }

        private void OnAnimatorMove()
        {
            if (this.character == null || this.animator == null || !this.character.ApplyingTurnRootMotion)
            {
                return;
            }

            this.character.ApplyTurnRootYaw(this.animator.deltaRotation);
            this.transform.localPosition = this.restLocalPosition;
        }

        private void CacheRestPose()
        {
            if (this.restCached)
            {
                return;
            }

            this.restLocalPosition = this.transform.localPosition;
            this.restCached = true;
        }
    }
}

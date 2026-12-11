using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Mecanim delivers <c>FootL</c> and <c>FootR</c> to the GameObject that owns the Animator.
    /// Each call plays the shared footstep cue at this transform, in 3D.
    /// </summary>
    public sealed class FootstepEvents : MonoBehaviour
    {
        /// <summary>
        /// Collapses the extra event a blend tree fires when two neighboring clips both
        /// cross a foot contact. Run steps are about 0.11s apart at full speed.
        /// </summary>
        public const float StepCooldownSeconds = 0.08f;

        private ScriptableAudioService audioService;
        private SoundCue cue;
        private float nextStepTime;

        public void Bind(ScriptableAudioService service, SoundCue stepCue)
        {
            this.audioService = service;
            this.cue = stepCue;
        }

        public void FootL()
        {
            this.Step();
        }

        public void FootR()
        {
            this.Step();
        }

        /// <summary>
        /// The archer release clips mark the loose with a Shoot event. The arrow itself
        /// fires when Attack is released, so this only keeps the event from logging a missing receiver.
        /// </summary>
        public void Shoot()
        {
        }

        private void Step()
        {
            if (Time.time < this.nextStepTime)
            {
                return;
            }

            this.nextStepTime = Time.time + StepCooldownSeconds;
            this.audioService?.PlayAt(this.cue, this.transform.position);
        }
    }
}

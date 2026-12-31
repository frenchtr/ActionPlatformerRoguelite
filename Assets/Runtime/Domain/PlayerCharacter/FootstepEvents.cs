using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter
{
    /// <summary>
    /// Mecanim delivers clip events to the GameObject that owns the Animator.
    /// <c>FootL</c> and <c>FootR</c> play the shared footstep cue at this transform, in 3D.
    /// <c>Hit</c>, <c>Land</c>, <c>Shoot</c>, and <c>WeaponSwitch</c> are received here so
    /// the imported clips do not log a missing receiver. Strike, travel, and the equipped
    /// weapon stay on their modules.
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
        /// Attack clips mark the strike with Hit. Damage stays on the weapon module.
        /// </summary>
        public void Hit()
        {
        }

        /// <summary>
        /// Dash and hop clips mark the plant with Land. Travel stays on the motor.
        /// </summary>
        public void Land()
        {
        }

        /// <summary>
        /// The archer release clips mark the loose with a Shoot event. The arrow itself
        /// fires when Attack is released.
        /// </summary>
        public void Shoot()
        {
        }

        /// <summary>
        /// Sheath clips mark the swap with WeaponSwitch. The equipped weapon stays on the weapon module.
        /// </summary>
        public void WeaponSwitch()
        {
        }

        private void Step()
        {
            if (UnityEngine.Time.time < this.nextStepTime)
            {
                return;
            }

            this.nextStepTime = UnityEngine.Time.time + StepCooldownSeconds;
            this.audioService?.PlayAt(this.cue, this.transform.position);
        }
    }
}

using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Draw, release, flesh-impact, and wall-surface cues for the bow. Playback goes through the shared audio service.
    /// </summary>
    public sealed class BowFeedbackAudio : MonoBehaviour
    {
        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private SoundCue drawCue;

        [SerializeField]
        private SoundCue releaseCue;

        [SerializeField]
        private SoundCue impactCue;

        [SerializeField]
        private SoundCue surfaceCue;

        private IAudioService audioOverride;

        public SoundCue DrawCue
        {
            get => this.drawCue;
            set => this.drawCue = value;
        }

        public SoundCue ReleaseCue
        {
            get => this.releaseCue;
            set => this.releaseCue = value;
        }

        public SoundCue ImpactCue
        {
            get => this.impactCue;
            set => this.impactCue = value;
        }

        public SoundCue SurfaceCue
        {
            get => this.surfaceCue;
            set => this.surfaceCue = value;
        }

        public IAudioService Playback => this.audioOverride ?? this.audioService;

        public void UseAudio(IAudioService audio)
        {
            this.audioOverride = audio;
        }

        public void PlayDraw()
        {
            this.Play(this.drawCue);
        }

        public void PlayRelease()
        {
            this.Play(this.releaseCue);
        }

        public void PlayImpact()
        {
            this.Play(this.impactCue);
        }

        private void Play(SoundCue cue)
        {
            if (cue == null)
            {
                return;
            }

            this.Playback?.Play(cue);
        }
    }
}

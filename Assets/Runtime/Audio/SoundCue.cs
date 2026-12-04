using UnityEngine;
using UnityEngine.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    /// <summary>
    /// Identity callers hold when requesting playback. Prefer an Audio Random Container asset
    /// on <see cref="Resource"/> so clip pick, pitch, and volume scatter stay in content.
    /// The concrete container type is not publicly scriptable in this Editor line, so the field
    /// is typed as <see cref="AudioResource"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Scriptables/Audio/Sound Cue")]
    public sealed class SoundCue : ScriptableObject
    {
        [SerializeField]
        private AudioBus bus = AudioBus.Sfx;

        [SerializeField]
        private AudioResource resource;

        [SerializeField]
        [Min(1)]
        private int voiceCap = 8;

        [SerializeField]
        [Min(0f)]
        private float minInterval;

        public AudioBus Bus => this.bus;

        public AudioResource Resource => this.resource;

        public int VoiceCap => this.voiceCap;

        public float MinInterval => this.minInterval;
    }
}

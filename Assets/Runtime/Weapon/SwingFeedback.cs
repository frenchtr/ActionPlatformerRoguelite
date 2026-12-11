using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// View of a swing. Not an ability slot: the driver calls Begin, Show, and End,
    /// and <see cref="SwingDamageEffect"/> reports connects.
    /// </summary>
    public sealed class SwingFeedback : MonoBehaviour
    {
        [SerializeField]
        private AttackSwipeFeedback swipeFeedback;

        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private SoundCue swingCue;

        [SerializeField]
        private SoundCue dashSwingCue;

        [SerializeField]
        private SoundCue hitCue;

        [SerializeField]
        private SoundCue riposteCue;

        public AttackSwipeFeedback SwipeFeedback
        {
            get => this.swipeFeedback;
            set => this.swipeFeedback = value;
        }

        public ScriptableAudioService AudioService
        {
            get => this.audioService;
            set => this.audioService = value;
        }

        public SoundCue SwingCue
        {
            get => this.swingCue;
            set => this.swingCue = value;
        }

        public SoundCue DashSwingCue
        {
            get => this.dashSwingCue;
            set => this.dashSwingCue = value;
        }

        public SoundCue HitCue
        {
            get => this.hitCue;
            set => this.hitCue = value;
        }

        public SoundCue RiposteCue
        {
            get => this.riposteCue;
            set => this.riposteCue = value;
        }

        public void Begin(GameObject owner)
        {
            var dash = owner != null
                ? owner.GetComponent<AdvanceModule>() ?? owner.GetComponentInParent<AdvanceModule>()
                : null;
            var cue = dash != null && dash.IsAdvancing
                ? this.dashSwingCue != null ? this.dashSwingCue : this.swingCue
                : this.swingCue;
            this.audioService?.Play(cue);
        }

        public void Show(Vector3 worldCenter, Vector3 size)
        {
            this.swipeFeedback?.Show(worldCenter, size);
        }

        public void End()
        {
            this.swipeFeedback?.Hide();
        }

        public void OnHit(bool wasRiposte)
        {
            this.audioService?.Play(wasRiposte ? this.riposteCue : this.hitCue);
        }
    }
}

using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.CombatVfx;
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
        private SlashStrikeVfx slashStrike;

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

        private bool connected;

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

        private void Awake()
        {
            if (this.slashStrike == null)
            {
                this.slashStrike = this.GetComponent<SlashStrikeVfx>();
            }
        }

        public void Begin(GameObject owner)
        {
            var dash = owner != null
                ? owner.GetComponent<DashModule>() ?? owner.GetComponentInParent<DashModule>()
                : null;
            var cue = dash != null && dash.IsDashing
                ? this.dashSwingCue != null ? this.dashSwingCue : this.swingCue
                : this.swingCue;
            this.audioService?.Play(cue);
        }

        public void Show(Vector3 worldCenter, Vector3 size)
        {
            this.swipeFeedback?.Show(worldCenter, size);
        }

        public bool Connected => this.connected;

        public void BeginSlash(Vector3 center, int facingSign, Vector3 size, float approachSeconds)
        {
            this.connected = false;
            this.slashStrike?.Begin(center, facingSign, size, approachSeconds);
        }

        public void MoveSlash(Vector3 center, int facingSign, Vector3 size)
        {
            this.slashStrike?.Move(center, facingSign, size);
        }

        public void ImpactSlash(Vector3 center, int facingSign)
        {
            this.slashStrike?.Impact(center, facingSign);
        }

        public void CancelSlash()
        {
            this.slashStrike?.Cancel();
        }

        public void End()
        {
            this.swipeFeedback?.Hide();
        }

        public void OnHit(bool wasRiposte)
        {
            this.connected = true;
            this.audioService?.Play(wasRiposte ? this.riposteCue : this.hitCue);
        }
    }
}

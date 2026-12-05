using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Hold-block defense: while guarding at impact, incoming damage is reduced to chip
    /// (<see cref="ChipDamageFraction"/> of the hit). No stamina.
    /// <para>
    /// Extension for APR-145 timed block: set <see cref="FullBlockArmed"/> while the player
    /// armed block inside the pre-impact window and is still holding through impact — that
    /// path fully mitigates instead of applying chip. This module does not arm that flag.
    /// </para>
    /// </summary>
    public class BlockModule : CharacterModule, IIncomingDamageMitigator
    {
        [SerializeField]
        [Range(0f, 1f)]
        [Tooltip("Fraction of incoming damage applied while hold-blocking (chip). 0.5 = half damage.")]
        private float chipDamageFraction = 0.5f;

        [SerializeField]
        private BlockGuardFeedback guardFeedback;

        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private SoundCue blockStartCue;

        private HealthBehaviour health;

        private bool registeredMitigator;

        private bool wasBlocking;

        public override int Priority => 15;

        /// <summary>
        /// True while the Block input is held and gameplay input is not locked.
        /// </summary>
        public bool IsBlocking { get; private set; }

        /// <summary>
        /// When true at impact while <see cref="IsBlocking"/>, damage is fully mitigated (no chip).
        /// Left false here; APR-145 timed-block arming sets this for the armed window.
        /// </summary>
        public bool FullBlockArmed { get; set; }

        /// <summary>
        /// Fraction of hit damage that still applies while hold-blocking (chip cost of turtling).
        /// </summary>
        public float ChipDamageFraction
        {
            get => this.chipDamageFraction;
            set => this.chipDamageFraction = Mathf.Clamp01(value);
        }

        private void Awake()
        {
            this.health = this.GetComponent<HealthBehaviour>()
                ?? this.GetComponentInChildren<HealthBehaviour>(true);

            if (this.guardFeedback == null)
            {
                this.guardFeedback = this.GetComponent<BlockGuardFeedback>()
                    ?? this.GetComponentInChildren<BlockGuardFeedback>(true);
            }
        }

        private void OnEnable()
        {
            this.TryRegisterMitigator();
        }

        private void OnDisable()
        {
            this.UnregisterMitigator();
            this.IsBlocking = false;
            this.wasBlocking = false;
            this.guardFeedback?.Hide();
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            this.TryRegisterMitigator();
            this.IsBlocking = context.Command.BlockHeld;
            // BlockDown is exposed on CharacterCommand for APR-145 arm timing; unused here.

            if (this.IsBlocking && !this.wasBlocking)
            {
                this.audioService?.Play(this.blockStartCue);
            }

            if (this.IsBlocking)
            {
                this.guardFeedback?.Show(context.FacingSign);
            }
            else if (this.wasBlocking)
            {
                this.guardFeedback?.Hide();
            }

            this.wasBlocking = this.IsBlocking;
        }

        public float MitigateIncomingDamage(IDamageSource source, float amount, IDamageType type)
        {
            if (!this.isActiveAndEnabled || !this.IsBlocking || amount <= 0f)
            {
                return amount;
            }

            if (this.FullBlockArmed)
            {
                return 0f;
            }

            return amount * Mathf.Clamp01(this.chipDamageFraction);
        }

        private void TryRegisterMitigator()
        {
            if (this.registeredMitigator || this.health?.Health == null)
            {
                return;
            }

            this.health.Health.AddDamageMitigator(this);
            this.registeredMitigator = true;
        }

        private void UnregisterMitigator()
        {
            if (!this.registeredMitigator || this.health?.Health == null)
            {
                this.registeredMitigator = false;
                return;
            }

            this.health.Health.RemoveDamageMitigator(this);
            this.registeredMitigator = false;
        }
    }
}

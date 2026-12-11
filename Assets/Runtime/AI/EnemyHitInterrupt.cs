using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// A hit outside a committed swing cancels chase/idle and holds the body briefly (APR-264).
    /// Telegraph, Active, and Recovery stay committed.
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    public sealed class EnemyHitInterrupt : MonoBehaviour
    {
        public const float DefaultStaggerDuration = 0.35f;

        [SerializeField]
        private HealthBehaviour healthBehaviour;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private AICommandBridge commandBridge;

        [SerializeField]
        private ChaseBehaviour chase;

        [SerializeField]
        private float staggerDuration = DefaultStaggerDuration;

        private float staggerRemaining;
        private AICombatBehaviourBase[] combatVerbs;
        private AIVerbBase[] verbs;

        private ISignalBus Bus => this.signalBus;

        public bool IsStaggered => this.staggerRemaining > 0f;

        public float StaggerRemaining => Mathf.Max(0f, this.staggerRemaining);

        private void Awake()
        {
            if (this.healthBehaviour == null)
            {
                this.healthBehaviour = this.GetComponent<HealthBehaviour>();
            }

            if (this.commandBridge == null)
            {
                this.commandBridge = this.GetComponent<AICommandBridge>();
            }

            if (this.chase == null)
            {
                this.chase = this.GetComponent<ChaseBehaviour>();
            }

            this.combatVerbs = this.GetComponents<AICombatBehaviourBase>();
            this.verbs = this.GetComponents<AIVerbBase>();
        }

        private void OnEnable()
        {
            this.Bus?.Subscribe<DamagedSignal>(this.OnDamaged);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.staggerRemaining = 0f;
        }

        private void Update()
        {
            if (this.staggerRemaining <= 0f)
            {
                return;
            }

            this.staggerRemaining = Mathf.Max(0f, this.staggerRemaining - Time.deltaTime);
            this.commandBridge?.Stop();
        }

        /// <summary>
        /// EditMode entry for a published <see cref="DamagedSignal"/>.
        /// </summary>
        public void HandleDamaged(DamagedSignal signal)
        {
            this.OnDamaged(signal);
        }

        /// <summary>
        /// EditMode tick that advances the stagger clock without waiting on Update.
        /// </summary>
        public void TickStagger(float deltaTime)
        {
            if (this.staggerRemaining <= 0f)
            {
                return;
            }

            this.staggerRemaining = Mathf.Max(0f, this.staggerRemaining - Mathf.Max(0f, deltaTime));
            this.commandBridge?.Stop();
        }

        private void OnDamaged(DamagedSignal signal)
        {
            if (this.healthBehaviour == null
                || !ReferenceEquals(signal.Target, this.healthBehaviour)
                || signal.Amount <= 0f)
            {
                return;
            }

            if (this.IsCombatCommitted())
            {
                return;
            }

            this.InterruptNeutral();
        }

        private bool IsCombatCommitted()
        {
            if (this.combatVerbs == null)
            {
                this.combatVerbs = this.GetComponents<AICombatBehaviourBase>();
            }

            for (var i = 0; i < this.combatVerbs.Length; i++)
            {
                var verb = this.combatVerbs[i];
                if (verb != null && verb.isActiveAndEnabled && verb.IsRunning)
                {
                    return true;
                }
            }

            return false;
        }

        private void InterruptNeutral()
        {
            if (this.chase != null && this.chase.IsRunning)
            {
                this.chase.Cancel();
            }

            if (this.verbs == null)
            {
                this.verbs = this.GetComponents<AIVerbBase>();
            }

            for (var i = 0; i < this.verbs.Length; i++)
            {
                var verb = this.verbs[i];
                if (verb == null || !verb.isActiveAndEnabled || !verb.IsRunning)
                {
                    continue;
                }

                if (verb is AICombatBehaviourBase)
                {
                    continue;
                }

                verb.Cancel();
            }

            this.commandBridge?.Stop();
            this.staggerRemaining = Mathf.Max(0.01f, this.staggerDuration);
        }
    }
}

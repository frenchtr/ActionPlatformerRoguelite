using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using Unity.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Evaluates health ratio against <see cref="CombatPhaseProfile"/>, writes phase state
    /// directly to the entity Blackboard, and pulses <see cref="CombatPhaseChangedEventChannel"/>
    /// when advancing into a new phase.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class CombatPhaseSensor : MonoBehaviour
    {
        [SerializeField]
        private BehaviorGraphAgent behaviorAgent;

        [SerializeField]
        private HealthBehaviour healthBehaviour;

        [SerializeField]
        private CombatPhaseProfile phaseProfile;

        private BlackboardReference boundBlackboard;
        private BlackboardVariable<float> currentHealthRatioVar;
        private BlackboardVariable<CombatPhase> currentCombatPhaseVar;
        private BlackboardVariable<float> recoveryRestDurationVar;
        private BlackboardVariable<CombatPhaseChangedEventChannel> phaseChangedChannelVar;

        private CombatPhaseChangedEventChannel runtimeChannel;
        private CombatPhase currentPhase = CombatPhase.PhaseOne;
        private bool initialized;

        public float CurrentHealthRatio { get; private set; } = 1f;

        public CombatPhase CurrentPhase => this.currentPhase;

        private void Awake()
        {
            if (this.behaviorAgent == null)
            {
                this.behaviorAgent = this.GetComponent<BehaviorGraphAgent>();
            }

            if (this.healthBehaviour == null)
            {
                this.healthBehaviour = this.GetComponent<HealthBehaviour>();
            }

            if (this.phaseProfile == null)
            {
                this.phaseProfile = this.GetComponent<CombatPhaseProfile>();
            }

            this.runtimeChannel = ScriptableObject.CreateInstance<CombatPhaseChangedEventChannel>();
            this.runtimeChannel.hideFlags = HideFlags.HideAndDontSave;
        }

        private void OnDestroy()
        {
            if (this.runtimeChannel != null)
            {
                Destroy(this.runtimeChannel);
                this.runtimeChannel = null;
            }
        }

        private void Start()
        {
            this.Refresh();
        }

        private void Update()
        {
            this.Refresh();
        }

        public void Refresh()
        {
            var ratio = this.ReadHealthRatio();
            this.CurrentHealthRatio = ratio;

            var nextPhase = this.phaseProfile != null
                ? this.phaseProfile.EvaluateHealthRatio(ratio)
                : CombatPhase.PhaseOne;

            var restDuration = this.phaseProfile != null
                ? this.phaseProfile.RecoveryRestDuration
                : 1f;

            var phaseAdvanced = this.initialized && nextPhase > this.currentPhase;
            this.currentPhase = nextPhase;
            this.initialized = true;

            this.EnsureBlackboardBindings();

            if (this.currentHealthRatioVar != null)
            {
                this.currentHealthRatioVar.Value = ratio;
            }

            if (this.currentCombatPhaseVar != null)
            {
                this.currentCombatPhaseVar.Value = nextPhase;
            }

            if (this.recoveryRestDurationVar != null)
            {
                this.recoveryRestDurationVar.Value = restDuration;
            }

            if (phaseAdvanced)
            {
                var channel = this.phaseChangedChannelVar != null
                    ? this.phaseChangedChannelVar.Value
                    : null;
                if (channel != null)
                {
                    channel.SendEventMessage(nextPhase);
                }
            }
        }

        private float ReadHealthRatio()
        {
            var health = this.healthBehaviour != null ? this.healthBehaviour.Health : null;
            if (health == null || health.Maximum.Value <= 0f)
            {
                return 1f;
            }

            return Mathf.Clamp01(health.Current.Value / health.Maximum.Value);
        }

        private void EnsureBlackboardBindings()
        {
            if (this.behaviorAgent == null)
            {
                return;
            }

            var currentBlackboard = this.behaviorAgent.BlackboardReference;
            if (currentBlackboard == null)
            {
                return;
            }

            if (ReferenceEquals(this.boundBlackboard, currentBlackboard))
            {
                return;
            }

            this.boundBlackboard = currentBlackboard;
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.CurrentHealthRatio, out this.currentHealthRatioVar);
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.CurrentCombatPhase, out this.currentCombatPhaseVar);
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.RecoveryRestDuration, out this.recoveryRestDurationVar);
            if (PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.CombatPhaseChanged, out this.phaseChangedChannelVar)
                && this.phaseChangedChannelVar != null
                && this.runtimeChannel != null)
            {
                this.phaseChangedChannelVar.Value = this.runtimeChannel;
            }
        }
    }
}

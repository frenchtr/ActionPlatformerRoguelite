using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using Unity.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Per-prefab and per-instance AI configuration injected into the entity's Blackboard
    /// so every entity shares <c>EntityShellGraph</c> while varying its Brain, verbs, and tuning.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class AIEntityInstanceConfig : MonoBehaviour
    {
        [SerializeField]
        private BehaviorGraphAgent behaviorAgent;

        [Header("Brain & Shell Verbs")]
        [SerializeField]
        private BehaviorGraph brainGraph;

        [SerializeField]
        private AIVerbTag phaseTransitionVerb;

        [SerializeField]
        private AIVerbTag idleVerb;

        [Header("Combat Thresholds")]
        [SerializeField]
        private float aggroDetectionRange = 9f;

        [SerializeField]
        private float meleeAttackRange = 1.6f;

        [SerializeField]
        private float longAttackRange = 8.5f;

        [SerializeField]
        [Range(0f, 1f)]
        private float lowHealthThreshold = 0.25f;

        [SerializeField]
        private float recoveryRestDuration = 0.2f;

        public BehaviorGraph BrainGraph => this.brainGraph;

        public AIVerbTag PhaseTransitionVerb => this.phaseTransitionVerb;

        public AIVerbTag IdleVerb => this.idleVerb;

        public float AggroDetectionRange => this.aggroDetectionRange;

        public float MeleeAttackRange => this.meleeAttackRange;

        public float LongAttackRange => this.longAttackRange;

        public float LowHealthThreshold => this.lowHealthThreshold;

        public float RecoveryRestDuration => this.recoveryRestDuration;

        private void Awake()
        {
            if (this.behaviorAgent == null)
            {
                this.behaviorAgent = this.GetComponent<BehaviorGraphAgent>();
            }

            this.ApplyToBlackboard();
        }

        private void OnEnable()
        {
            this.ApplyToBlackboard();
        }

        private void Start()
        {
            this.ApplyToBlackboard();
        }

        public void ApplyOverrides(
            BehaviorGraph brain = null,
            AIVerbTag phaseVerb = null,
            AIVerbTag idle = null,
            float? aggroRange = null,
            float? meleeRange = null,
            float? longRange = null,
            float? lowHealth = null,
            float? recoveryRest = null,
            bool overrideBrain = false,
            bool overridePhaseVerb = false,
            bool overrideIdleVerb = false)
        {
            if (overrideBrain || brain != null)
            {
                this.brainGraph = brain;
            }

            if (overridePhaseVerb || phaseVerb != null)
            {
                this.phaseTransitionVerb = phaseVerb;
            }

            if (overrideIdleVerb || idle != null)
            {
                this.idleVerb = idle;
            }

            if (aggroRange.HasValue)
            {
                this.aggroDetectionRange = aggroRange.Value;
            }

            if (meleeRange.HasValue)
            {
                this.meleeAttackRange = meleeRange.Value;
            }

            if (longRange.HasValue)
            {
                this.longAttackRange = longRange.Value;
            }

            if (lowHealth.HasValue)
            {
                this.lowHealthThreshold = Mathf.Clamp01(lowHealth.Value);
            }

            if (recoveryRest.HasValue)
            {
                this.recoveryRestDuration = Mathf.Max(0f, recoveryRest.Value);
            }

            this.ApplyToBlackboard();
        }

        public void ApplyToBlackboard()
        {
            if (this.behaviorAgent == null)
            {
                this.behaviorAgent = this.GetComponent<BehaviorGraphAgent>();
                if (this.behaviorAgent == null)
                {
                    return;
                }
            }

            if (PlayerTargetSensor.TryBindVariable<BehaviorGraph>(
                    this.behaviorAgent,
                    AIBlackboardVariableNames.BrainGraph,
                    out var brainVar))
            {
                brainVar.Value = this.brainGraph;
            }

            if (PlayerTargetSensor.TryBindVariable<AIVerbTag>(
                    this.behaviorAgent,
                    AIBlackboardVariableNames.PhaseTransitionVerb,
                    out var phaseVerbVar))
            {
                phaseVerbVar.Value = this.phaseTransitionVerb;
            }

            if (PlayerTargetSensor.TryBindVariable<AIVerbTag>(
                    this.behaviorAgent,
                    AIBlackboardVariableNames.IdleVerb,
                    out var idleVerbVar))
            {
                idleVerbVar.Value = this.idleVerb;
            }

            if (PlayerTargetSensor.TryBindVariable<float>(
                    this.behaviorAgent,
                    AIBlackboardVariableNames.AggroDetectionRange,
                    out var aggroVar))
            {
                aggroVar.Value = this.aggroDetectionRange;
            }

            if (PlayerTargetSensor.TryBindVariable<float>(
                    this.behaviorAgent,
                    AIBlackboardVariableNames.MeleeAttackRange,
                    out var meleeVar))
            {
                meleeVar.Value = this.meleeAttackRange;
            }

            if (PlayerTargetSensor.TryBindVariable<float>(
                    this.behaviorAgent,
                    AIBlackboardVariableNames.LongAttackRange,
                    out var longVar))
            {
                longVar.Value = this.longAttackRange;
            }

            if (PlayerTargetSensor.TryBindVariable<float>(
                    this.behaviorAgent,
                    AIBlackboardVariableNames.LowHealthThreshold,
                    out var lowHealthVar))
            {
                lowHealthVar.Value = this.lowHealthThreshold;
            }

            if (PlayerTargetSensor.TryBindVariable<float>(
                    this.behaviorAgent,
                    AIBlackboardVariableNames.RecoveryRestDuration,
                    out var recoveryVar))
            {
                recoveryVar.Value = this.recoveryRestDuration;
            }
        }
    }
}

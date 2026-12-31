using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using Unity.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Writes squad-coordination facts (attack token, horizontal slot offset, ally count,
    /// lowest ally health ratio, support target) into the entity Blackboard each frame.
    /// Falls back to safe solo defaults when not registered with a <see cref="SquadCoordinator"/>.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class SquadMemberSensor : MonoBehaviour
    {
        [SerializeField]
        private BehaviorGraphAgent behaviorAgent;

        [SerializeField]
        private PlayerTargetSensor targetSensor;

        [SerializeField]
        private HealthBehaviour healthBehaviour;

        private SquadCoordinator coordinator;
        private BlackboardReference boundBlackboard;
        private BlackboardVariable<bool> hasAttackTokenVar;
        private BlackboardVariable<float> assignedSlotOffsetVar;
        private BlackboardVariable<int> livingAllyCountVar;
        private BlackboardVariable<float> lowestAllyHealthRatioVar;
        private BlackboardVariable<GameObject> supportTargetVar;

        public SquadCoordinator Coordinator => this.coordinator;

        public bool HasAttackToken { get; private set; } = true;

        public float AssignedSlotOffset { get; private set; }

        public int LivingAllyCount { get; private set; }

        public float LowestAllyHealthRatio { get; private set; } = 1f;

        public GameObject SupportTarget { get; private set; }

        public float DistanceToPlayer => this.targetSensor != null ? this.targetSensor.DistanceToPlayer : 999f;

        public float HealthRatio
        {
            get
            {
                var health = this.healthBehaviour != null ? this.healthBehaviour.Health : null;
                if (health == null || health.Maximum.Value <= 0f)
                {
                    return 1f;
                }

                return Mathf.Clamp01(health.Current.Value / health.Maximum.Value);
            }
        }

        public bool IsAlive
        {
            get
            {
                var health = this.healthBehaviour != null ? this.healthBehaviour.Health : null;
                return health == null || health.Current.Value > 0f;
            }
        }

        private void Awake()
        {
            if (this.behaviorAgent == null)
            {
                this.behaviorAgent = this.GetComponent<BehaviorGraphAgent>();
            }

            if (this.targetSensor == null)
            {
                this.targetSensor = this.GetComponent<PlayerTargetSensor>();
            }

            if (this.healthBehaviour == null)
            {
                this.healthBehaviour = this.GetComponent<HealthBehaviour>();
            }
        }

        private void Start()
        {
            this.Refresh();
        }

        private void Update()
        {
            if (this.coordinator == null)
            {
                this.ResetToSoloDefaults();
            }

            this.WriteToBlackboard();
        }

        private void OnDisable()
        {
            if (this.coordinator != null)
            {
                var previous = this.coordinator;
                this.coordinator = null;
                previous.Unregister(this);
            }
        }

        public void AttachCoordinator(SquadCoordinator newCoordinator)
        {
            if (this.coordinator != null && this.coordinator != newCoordinator)
            {
                var previous = this.coordinator;
                this.coordinator = null;
                previous.Unregister(this);
            }

            this.coordinator = newCoordinator;
        }

        public void DetachCoordinator()
        {
            this.coordinator = null;
            this.ResetToSoloDefaults();
            this.WriteToBlackboard();
        }

        public void SetSquadState(
            bool hasAttackToken,
            float assignedSlotOffset,
            int livingAllyCount,
            float lowestAllyHealthRatio,
            GameObject supportTarget)
        {
            this.HasAttackToken = hasAttackToken;
            this.AssignedSlotOffset = assignedSlotOffset;
            this.LivingAllyCount = Mathf.Max(0, livingAllyCount);
            this.LowestAllyHealthRatio = Mathf.Clamp01(lowestAllyHealthRatio);
            this.SupportTarget = supportTarget;
            this.WriteToBlackboard();
        }

        public void Refresh()
        {
            if (this.coordinator == null)
            {
                this.ResetToSoloDefaults();
            }

            this.WriteToBlackboard();
        }

        private void ResetToSoloDefaults()
        {
            this.HasAttackToken = true;
            this.AssignedSlotOffset = 0f;
            this.LivingAllyCount = 0;
            this.LowestAllyHealthRatio = 1f;
            this.SupportTarget = null;
        }

        private void WriteToBlackboard()
        {
            this.EnsureBlackboardBindings();

            if (this.hasAttackTokenVar != null)
            {
                this.hasAttackTokenVar.Value = this.HasAttackToken;
            }

            if (this.assignedSlotOffsetVar != null)
            {
                this.assignedSlotOffsetVar.Value = this.AssignedSlotOffset;
            }

            if (this.livingAllyCountVar != null)
            {
                this.livingAllyCountVar.Value = this.LivingAllyCount;
            }

            if (this.lowestAllyHealthRatioVar != null)
            {
                this.lowestAllyHealthRatioVar.Value = this.LowestAllyHealthRatio;
            }

            if (this.supportTargetVar != null)
            {
                this.supportTargetVar.Value = this.SupportTarget;
            }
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
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.HasAttackToken, out this.hasAttackTokenVar);
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.AssignedSlotOffset, out this.assignedSlotOffsetVar);
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.LivingAllyCount, out this.livingAllyCountVar);
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.LowestAllyHealthRatio, out this.lowestAllyHealthRatioVar);
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.SupportTarget, out this.supportTargetVar);
        }
    }
}

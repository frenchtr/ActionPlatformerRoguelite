using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using Unity.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Resolves the player target and writes spatial target context directly to the entity Blackboard.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class PlayerTargetSensor : MonoBehaviour, IPlayerTargetContext
    {
        private const float NoTargetDistance = 999f;

        [SerializeField]
        private BehaviorGraphAgent behaviorAgent;

        [SerializeField]
        private Transform playerTarget;

        [SerializeField]
        [Tooltip("Automatic fallback used to resolve the player when none was explicitly injected.")]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private float elevatedHeightThreshold = 1.35f;

        private BlackboardReference boundBlackboard;
        private BlackboardVariable<GameObject> playerTargetVar;
        private BlackboardVariable<bool> hasPlayerTargetVar;
        private BlackboardVariable<float> distanceToPlayerVar;
        private BlackboardVariable<float> verticalOffsetToPlayerVar;
        private BlackboardVariable<bool> isPlayerElevatedVar;

        public Transform PlayerTarget
        {
            get
            {
                if (TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.PrototypeAbilityRuntime.HidesPlayerFromEnemies)
                {
                    return null;
                }

                if (this.playerTarget == null && this.playerService != null)
                {
                    var root = this.playerService.Player?.Root;
                    if (root != null)
                    {
                        this.playerTarget = root;
                    }
                }

                return this.playerTarget;
            }
        }

        public float DistanceToPlayer { get; private set; } = NoTargetDistance;

        public float VerticalOffsetToPlayer { get; private set; }

        public bool IsPlayerElevated { get; private set; }

        private void Awake()
        {
            if (this.behaviorAgent == null)
            {
                this.behaviorAgent = this.GetComponent<BehaviorGraphAgent>();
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

        public void SetPlayerTarget(Transform target)
        {
            this.playerTarget = target;
            this.Refresh();
        }

        public void Refresh()
        {
            var target = this.PlayerTarget;
            if (TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.PrototypeAbilityRuntime.HidesPlayerFromEnemies)
            {
                target = null;
            }

            var hasTarget = target != null;
            var here = this.transform.position;

            this.DistanceToPlayer = hasTarget ? Mathf.Abs(target.position.x - here.x) : NoTargetDistance;
            this.VerticalOffsetToPlayer = hasTarget ? target.position.y - here.y : 0f;
            this.IsPlayerElevated = hasTarget && this.VerticalOffsetToPlayer >= this.elevatedHeightThreshold;

            this.EnsureBlackboardBindings();

            if (this.playerTargetVar != null)
            {
                this.playerTargetVar.Value = hasTarget ? target.gameObject : null;
            }

            if (this.hasPlayerTargetVar != null)
            {
                this.hasPlayerTargetVar.Value = hasTarget;
            }

            if (this.distanceToPlayerVar != null)
            {
                this.distanceToPlayerVar.Value = this.DistanceToPlayer;
            }

            if (this.verticalOffsetToPlayerVar != null)
            {
                this.verticalOffsetToPlayerVar.Value = this.VerticalOffsetToPlayer;
            }

            if (this.isPlayerElevatedVar != null)
            {
                this.isPlayerElevatedVar.Value = this.IsPlayerElevated;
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
            TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.PlayerTarget, out this.playerTargetVar);
            TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.HasPlayerTarget, out this.hasPlayerTargetVar);
            TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.DistanceToPlayer, out this.distanceToPlayerVar);
            TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.VerticalOffsetToPlayer, out this.verticalOffsetToPlayerVar);
            TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.IsPlayerElevated, out this.isPlayerElevatedVar);
        }

        internal static bool TryBindVariable<T>(
            BehaviorGraphAgent agent,
            string variableName,
            out BlackboardVariable<T> variable)
        {
            variable = null;
            if (agent == null || string.IsNullOrEmpty(variableName))
            {
                return false;
            }

            if (agent.BlackboardReference != null
                && agent.BlackboardReference.GetVariable(variableName, out variable))
            {
                return true;
            }

            return agent.GetVariable(variableName, out variable);
        }
    }
}

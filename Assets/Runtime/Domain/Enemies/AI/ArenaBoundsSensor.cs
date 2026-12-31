using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using Unity.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Probes left/right arena walls and writes facing wall distance and player corneredness
    /// directly to the entity Blackboard.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class ArenaBoundsSensor : MonoBehaviour
    {
        [SerializeField]
        private BehaviorGraphAgent behaviorAgent;

        [SerializeField]
        private PlayerTargetSensor playerTargetSensor;

        [SerializeField]
        private CharacterMovementController movementController;

        [SerializeField]
        [Tooltip("Used when no wall collider is detected by horizontal raycasts.")]
        private float arenaFallbackHalfWidth = 14f;

        [SerializeField]
        private float arenaEdgeMargin = 1.5f;

        [SerializeField]
        private float probeDistance = 80f;

        private float arenaMinX;
        private float arenaMaxX;
        private bool arenaProbed;

        private BlackboardReference boundBlackboard;
        private BlackboardVariable<float> distanceToFacingWallVar;
        private BlackboardVariable<float> playerCornerednessRatioVar;

        public float ArenaMinX
        {
            get
            {
                if (!this.arenaProbed)
                {
                    this.RefreshArena();
                }

                return this.arenaMinX;
            }
        }

        public float ArenaMaxX
        {
            get
            {
                if (!this.arenaProbed)
                {
                    this.RefreshArena();
                }

                return this.arenaMaxX;
            }
        }

        public float ArenaEdgeMargin => this.arenaEdgeMargin;

        public float DistanceToFacingWall { get; private set; }

        public float PlayerCornerednessRatio { get; private set; }

        private void Awake()
        {
            if (this.behaviorAgent == null)
            {
                this.behaviorAgent = this.GetComponent<BehaviorGraphAgent>();
            }

            if (this.playerTargetSensor == null)
            {
                this.playerTargetSensor = this.GetComponent<PlayerTargetSensor>();
            }

            if (this.movementController == null)
            {
                this.movementController = this.GetComponent<CharacterMovementController>();
            }
        }

        private void Start()
        {
            this.RefreshArena();
            this.Refresh();
        }

        private void Update()
        {
            this.Refresh();
        }

        public void RefreshArena()
        {
            var origin = this.transform.position + Vector3.up;
            var x = this.transform.position.x;
            var minX = x - this.arenaFallbackHalfWidth;
            var maxX = x + this.arenaFallbackHalfWidth;

            if (this.TryProbeWall(origin, Vector3.left, out var left))
            {
                minX = left;
            }

            if (this.TryProbeWall(origin, Vector3.right, out var right))
            {
                maxX = right;
            }

            minX += this.arenaEdgeMargin;
            maxX -= this.arenaEdgeMargin;
            if (minX > maxX)
            {
                minX = maxX = (minX + maxX) * 0.5f;
            }

            this.arenaMinX = minX;
            this.arenaMaxX = maxX;
            this.arenaProbed = true;
        }

        public void Refresh()
        {
            if (!this.arenaProbed)
            {
                this.RefreshArena();
            }

            var facingSign = this.movementController != null
                ? this.movementController.FacingSign
                : (this.transform.localScale.x >= 0f ? 1 : -1);

            var rightWallX = this.arenaMaxX + this.arenaEdgeMargin;
            var leftWallX = this.arenaMinX - this.arenaEdgeMargin;
            var hereX = this.transform.position.x;

            this.DistanceToFacingWall = facingSign >= 0
                ? Mathf.Max(0f, rightWallX - hereX)
                : Mathf.Max(0f, hereX - leftWallX);

            var target = this.playerTargetSensor != null ? this.playerTargetSensor.PlayerTarget : null;
            this.PlayerCornerednessRatio = ComputeCornerednessRatio(
                target != null ? target.position.x : 0f,
                target != null,
                this.arenaMinX,
                this.arenaMaxX);

            this.EnsureBlackboardBindings();

            if (this.distanceToFacingWallVar != null)
            {
                this.distanceToFacingWallVar.Value = this.DistanceToFacingWall;
            }

            if (this.playerCornerednessRatioVar != null)
            {
                this.playerCornerednessRatioVar.Value = this.PlayerCornerednessRatio;
            }
        }

        public static float ComputeCornerednessRatio(
            float playerX,
            bool hasPlayer,
            float minX,
            float maxX)
        {
            if (!hasPlayer)
            {
                return 0f;
            }

            var halfSpan = (maxX - minX) * 0.5f;
            if (halfSpan <= 0.001f)
            {
                return 0f;
            }

            var centerX = (minX + maxX) * 0.5f;
            return Mathf.Clamp01(Mathf.Abs(playerX - centerX) / halfSpan);
        }

        private bool TryProbeWall(Vector3 origin, Vector3 direction, out float wallX)
        {
            var hits = Physics.RaycastAll(origin, direction, this.probeDistance, ~0, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            var found = false;
            wallX = 0f;

            for (var i = 0; i < hits.Length; i++)
            {
                var wallCollider = hits[i].collider;
                if (wallCollider == null
                    || wallCollider.transform.root == this.transform.root
                    || wallCollider.GetComponentInParent<IHasHealth>() != null)
                {
                    continue;
                }

                if (hits[i].distance < best)
                {
                    best = hits[i].distance;
                    wallX = hits[i].point.x;
                    found = true;
                }
            }

            return found;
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
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.DistanceToFacingWall, out this.distanceToFacingWallVar);
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.PlayerCornerednessRatio, out this.playerCornerednessRatioVar);
        }
    }
}

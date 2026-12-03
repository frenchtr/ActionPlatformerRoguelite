using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// The boss's eyes. Finds the player, probes the arena walls, and turns both into a
    /// <see cref="BossSituation"/>. Holds no combat logic, so it can sit behind a Behavior
    /// action that copies the situation into blackboard variables.
    /// </summary>
    public sealed class BossSensor : MonoBehaviour
    {
        [SerializeField]
        private Transform player;

        [Tooltip("Fallback used to find the player when none was injected.")]
        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private HealthBehaviour selfHealth;

        [Tooltip("Used when no wall is found by probing left and right of the boss.")]
        [SerializeField]
        private float arenaFallbackHalfWidth = 14f;

        [SerializeField]
        private float arenaEdgeMargin = 1.5f;

        private float arenaMinX;
        private float arenaMaxX;
        private bool arenaProbed;

        public float ArenaMinX => this.arenaMinX;

        public float ArenaMaxX => this.arenaMaxX;

        public float ArenaEdgeMargin => this.arenaEdgeMargin;

        public Transform Player
        {
            get
            {
                if (this.player == null && this.playerService != null)
                {
                    var root = this.playerService.Player?.Root;
                    if (root != null)
                    {
                        this.player = root;
                    }
                }

                return this.player;
            }
        }

        /// <summary>
        /// Injects the player transform. Prefer SerializeField wiring or encounter-activator injection over scene search.
        /// </summary>
        public void SetPlayer(Transform playerRoot)
        {
            if (playerRoot != null)
            {
                this.player = playerRoot;
            }
        }

        public float HealthRatio()
        {
            if (this.selfHealth == null)
            {
                this.selfHealth = this.GetComponent<HealthBehaviour>();
            }

            var health = this.selfHealth != null ? this.selfHealth.Health : null;
            if (health == null || health.Maximum.Value <= 0f)
            {
                return 1f;
            }

            return Mathf.Clamp01(health.Current.Value / health.Maximum.Value);
        }

        public BossSituation Sense(int phaseIndex)
        {
            if (!this.arenaProbed)
            {
                this.RefreshArena();
            }

            var here = this.transform.position;
            var target = this.Player;
            var situation = new BossSituation
            {
                HasPlayer = target != null,
                BossX = here.x,
                PlayerX = target != null ? target.position.x : here.x,
                HorizontalDistance = target != null ? Mathf.Abs(target.position.x - here.x) : 6f,
                VerticalOffset = target != null ? target.position.y - here.y : 0f,
                HealthRatio = this.HealthRatio(),
                PhaseIndex = phaseIndex,
                ArenaMinX = this.arenaMinX,
                ArenaMaxX = this.arenaMaxX,
            };

            return situation;
        }

        public void RefreshArena()
        {
            var origin = this.transform.position + Vector3.up;
            var x = this.transform.position.x;
            var minX = x - this.arenaFallbackHalfWidth;
            var maxX = x + this.arenaFallbackHalfWidth;

            if (TryProbeWall(origin, Vector3.left, out var left))
            {
                minX = left;
            }

            if (TryProbeWall(origin, Vector3.right, out var right))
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

        private static bool TryProbeWall(Vector3 origin, Vector3 direction, out float wallX)
        {
            var hits = Physics.RaycastAll(origin, direction, 80f, ~0, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            var found = false;
            wallX = 0f;

            for (var i = 0; i < hits.Length; i++)
            {
                var wallCollider = hits[i].collider;
                if (wallCollider == null || wallCollider.GetComponentInParent<IHasHealth>() != null)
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
    }
}

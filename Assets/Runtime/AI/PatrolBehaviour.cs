using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Continuous patrol locomotion verb driven by <see cref="PatrolMovement"/> and KCC wall feedback.
    /// </summary>
    public sealed class PatrolBehaviour : MonoBehaviour, IAIBehaviour, IAIVerb
    {
        [Header("Verb Identity")]
        [SerializeField]
        private AIVerbTag verbTag;

        [SerializeField]
        private VerbFacingPolicy facingPolicy = VerbFacingPolicy.None;

        [Header("Patrol Settings")]
        [SerializeField]
        private AICommandBridge commandBridge;

        [SerializeField]
        private AIMotionModule motionModule;

        [SerializeField]
        private float patrolHalfWidth = 2f;

        [SerializeField]
        private int initialFacingSign = 1;

        [SerializeField]
        private bool reverseOnWallHit = true;

        private PatrolMovement patrol;
        private float originX;
        private bool isRunning;

        public AIVerbTag VerbTag => this.verbTag;

        public VerbFacingPolicy FacingPolicy => this.facingPolicy;

        public bool IsRunning => this.isRunning;

        public bool CanRun => this.isActiveAndEnabled;

        public bool CanActivate => this.CanRun;

        public bool TryBegin() => this.Begin();

        public int FacingSign => this.patrol != null ? this.patrol.FacingSign : this.initialFacingSign;

        public float OriginX => this.originX;

        private void Awake()
        {
            if (this.commandBridge == null)
            {
                this.commandBridge = this.GetComponent<AICommandBridge>();
            }

            if (this.motionModule == null)
            {
                this.motionModule = this.GetComponent<AIMotionModule>();
            }

            this.patrol = new PatrolMovement(this.initialFacingSign);
            this.originX = this.transform.position.x;
        }

        private void OnDisable()
        {
            this.Cancel();
        }

        private void Update()
        {
            if (!this.isRunning)
            {
                return;
            }

            if (this.reverseOnWallHit
                && this.motionModule != null
                && this.motionModule.HasWallContact
                && Mathf.Sign(this.motionModule.WallContactNormal.x) == -this.patrol.FacingSign)
            {
                var reversed = -this.patrol.FacingSign;
                this.patrol = new PatrolMovement(reversed);
                this.originX = this.transform.position.x + (reversed * this.patrolHalfWidth);
            }
            else
            {
                this.patrol.Tick(this.transform.position.x, this.originX, this.patrolHalfWidth);
            }

            this.commandBridge?.SetMoveX(this.patrol.FacingSign);
        }

        public bool Begin()
        {
            if (!this.CanRun)
            {
                return false;
            }

            this.patrol ??= new PatrolMovement(this.initialFacingSign);
            this.originX = this.transform.position.x;
            this.isRunning = true;
            this.commandBridge?.SetMoveX(this.patrol.FacingSign);
            return true;
        }

        public void Cancel()
        {
            if (!this.isRunning)
            {
                return;
            }

            this.isRunning = false;
            this.commandBridge?.Stop();
        }
    }
}

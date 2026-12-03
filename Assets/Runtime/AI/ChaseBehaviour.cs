using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Continuous chase locomotion verb that steers toward <see cref="PlayerTargetSensor.PlayerTarget"/>
    /// until within the configured stopping distance.
    /// </summary>
    public sealed class ChaseBehaviour : MonoBehaviour, IAIBehaviour
    {
        [SerializeField]
        private AICommandBridge commandBridge;

        [SerializeField]
        private PlayerTargetSensor targetSensor;

        [SerializeField]
        private float defaultStoppingDistance = 1.5f;

        private float activeStoppingDistance;
        private bool isRunning;

        public bool IsRunning => this.isRunning;

        public bool CanRun => this.isActiveAndEnabled && this.targetSensor != null && this.targetSensor.PlayerTarget != null;

        public bool HasReachedTarget { get; private set; }

        private void Awake()
        {
            if (this.commandBridge == null)
            {
                this.commandBridge = this.GetComponent<AICommandBridge>();
            }

            if (this.targetSensor == null)
            {
                this.targetSensor = this.GetComponent<PlayerTargetSensor>();
            }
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

            this.StepChase();
        }

        public bool Begin()
        {
            return this.Begin(this.defaultStoppingDistance);
        }

        public bool Begin(float stoppingDistance)
        {
            if (!this.CanRun)
            {
                return false;
            }

            this.activeStoppingDistance = Mathf.Max(0.1f, stoppingDistance > 0f ? stoppingDistance : this.defaultStoppingDistance);
            this.HasReachedTarget = false;
            this.isRunning = true;
            this.StepChase();
            return true;
        }

        public void Cancel()
        {
            if (!this.isRunning)
            {
                return;
            }

            this.isRunning = false;
            this.HasReachedTarget = false;
            this.commandBridge?.Stop();
        }

        private void StepChase()
        {
            var target = this.targetSensor != null ? this.targetSensor.PlayerTarget : null;
            if (target == null)
            {
                this.Cancel();
                return;
            }

            var deltaX = target.position.x - this.transform.position.x;
            var absDelta = Mathf.Abs(deltaX);
            if (absDelta <= this.activeStoppingDistance)
            {
                this.HasReachedTarget = true;
                this.commandBridge?.Stop();
                this.commandBridge?.FaceTarget(target);
                return;
            }

            this.HasReachedTarget = false;
            this.commandBridge?.SetMoveX(deltaX > 0f ? 1f : -1f);
        }
    }
}

using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using Unity.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Launches a foe away from a Skyfall impact on a slower, readable arc and
    /// interrupts its AI verb for the flight. The arc stays on the XY play plane.
    /// </summary>
    public sealed class SkyfallKnockbackReceiver : MonoBehaviour
    {
        private Vector3 startPosition;
        private float directionSign;
        private float distance;
        private float duration;
        private float height;
        private float elapsed;
        private bool running;
        private AIMotionModule motionModule;
        private AICommandBridge commandBridge;
        private BehaviorGraphAgent behaviorAgent;
        private bool behaviorAgentDisabled;

        public bool IsRunning => this.running;

        public float Elapsed => this.elapsed;

        public float Duration => this.duration;

        public void Begin(Vector3 fromImpact, float knockDistance, float knockTime, float knockHeight)
        {
            this.startPosition = this.transform.position;
            var deltaX = this.startPosition.x - fromImpact.x;
            this.directionSign = Mathf.Abs(deltaX) > 0.001f ? Mathf.Sign(deltaX) : 1f;
            this.distance = Mathf.Max(0f, knockDistance);
            this.duration = Mathf.Max(0.05f, knockTime);
            this.height = Mathf.Max(0f, knockHeight);
            this.elapsed = 0f;
            this.running = true;

            this.InterruptAi();

            this.motionModule = this.GetComponent<AIMotionModule>();
            if (this.motionModule != null)
            {
                this.motionModule.StartLeapArc(
                    this.startPosition.x + (this.directionSign * this.distance),
                    this.height,
                    this.duration);
            }
        }

        /// <summary>Advances the arc. Public so EditMode tests can step the flight.</summary>
        public void Tick(float deltaTime)
        {
            if (!this.running)
            {
                return;
            }

            this.elapsed += Mathf.Max(0f, deltaTime);
            var progress = Mathf.Clamp01(this.elapsed / this.duration);
            if (this.motionModule == null)
            {
                this.transform.position = EvaluateArc(
                    this.startPosition,
                    this.directionSign,
                    this.distance,
                    this.height,
                    progress);
            }

            if (this.elapsed >= this.duration)
            {
                this.Finish();
            }
        }

        public static Vector3 EvaluateArc(
            Vector3 start,
            float directionSign,
            float distance,
            float height,
            float normalizedTime)
        {
            var t = Mathf.Clamp01(normalizedTime);
            return new Vector3(
                start.x + (directionSign * distance * t),
                start.y + (Mathf.Sin(t * Mathf.PI) * height),
                start.z);
        }

        private void Update()
        {
            this.Tick(UnityEngine.Time.deltaTime);
        }

        private void OnDisable()
        {
            this.Finish();
        }

        private void InterruptAi()
        {
            var verbs = this.GetComponentsInChildren<AIVerbBase>(true);
            for (var i = 0; i < verbs.Length; i++)
            {
                var verb = verbs[i];
                if (verb == null)
                {
                    continue;
                }

                if (verb.IsRunning)
                {
                    verb.Cancel();
                }
            }

            this.commandBridge = this.GetComponent<AICommandBridge>();
            this.commandBridge?.Stop();

            this.behaviorAgent = this.GetComponent<BehaviorGraphAgent>();
            if (this.behaviorAgent != null && this.behaviorAgent.enabled)
            {
                this.behaviorAgent.enabled = false;
                this.behaviorAgentDisabled = true;
            }
        }

        private void RestoreAi()
        {
            if (this.behaviorAgentDisabled && this.behaviorAgent != null)
            {
                this.behaviorAgent.enabled = true;
            }

            this.behaviorAgentDisabled = false;
        }

        private void Finish()
        {
            if (!this.running)
            {
                return;
            }

            this.running = false;
            this.elapsed = 0f;
            this.RestoreAi();
        }
    }
}

using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using Unity.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Watches chase progress and nearby geometry, then writes <see cref="AIBlackboardVariableNames.IsStuck"/>
    /// and <see cref="AIBlackboardVariableNames.StuckEscape"/> for the behavior tree.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class StuckSensor : MonoBehaviour
    {
        private const float DefaultAggroRange = 12f;
        private const float DefaultMoveSpeed = 3.5f;

        private BehaviorGraphAgent behaviorAgent;
        private PlayerTargetSensor targetSensor;
        private AIMotionModule motionModule;
        private MoveModule moveModule;
        private CharacterMovementController movement;
        private KinematicCharacterController.KinematicCharacterMotor motor;

        private BlackboardReference boundBlackboard;
        private BlackboardVariable<bool> isStuckVar;
        private BlackboardVariable<StuckEscape> stuckEscapeVar;
        private BlackboardVariable<float> aggroRangeVar;
        private BlackboardVariable<float> slotOffsetVar;

        private float windowStartTime;
        private float windowStartX;
        private bool windowReady;
        private float suppressUntil;
        private StuckEscape suppressedEscape = StuckEscape.None;

        public StuckAssessment Assessment { get; private set; } = StuckAssessment.Clear;

        public int EscapeMoveSign { get; private set; } = 1;

        public float EscapeRise { get; private set; }

        public float EscapeCeiling { get; private set; } = 99f;

        public float BodyHeight
        {
            get
            {
                if (this.motor != null && this.motor.Capsule != null)
                {
                    return this.motor.Capsule.height;
                }

                var capsule = this.GetComponent<CapsuleCollider>();
                return capsule != null ? capsule.height : StuckEscapePlanner.DefaultBodyHeight;
            }
        }

        private void Awake()
        {
            this.behaviorAgent = this.GetComponent<BehaviorGraphAgent>();
            this.targetSensor = this.GetComponent<PlayerTargetSensor>();
            this.motionModule = this.GetComponent<AIMotionModule>();
            this.moveModule = this.GetComponent<MoveModule>();
            this.movement = this.GetComponent<CharacterMovementController>();
            this.motor = this.movement != null ? this.movement.Motor : this.GetComponent<KinematicCharacterController.KinematicCharacterMotor>();
            this.windowStartTime = UnityEngine.Time.time;
            this.windowStartX = this.transform.position.x;
            this.windowReady = true;
        }

        private void Update()
        {
            this.Refresh();
        }

        public void NotifyHopFinished(StuckEscape escape)
        {
            if (escape == StuckEscape.None)
            {
                return;
            }

            this.suppressedEscape = escape;
            this.suppressUntil = UnityEngine.Time.time + StuckEscapePlanner.HopCooldownSeconds;
            this.Refresh();
        }

        public void Refresh()
        {
            var query = this.BuildQuery();
            this.Assessment = StuckEscapePlanner.Evaluate(query);
            this.WriteBlackboard();
        }

        private StuckQuery BuildQuery()
        {
            var grounded = this.motor != null && this.motor.GroundingStatus.IsStableOnGround;
            var target = this.targetSensor != null ? this.targetSensor.PlayerTarget : null;
            var distance = this.targetSensor != null ? this.targetSensor.DistanceToPlayer : 999f;
            var aggro = this.aggroRangeVar != null ? this.aggroRangeVar.Value : DefaultAggroRange;
            var inAggro = target != null && distance <= aggro;
            var playerHeight = this.targetSensor != null ? this.targetSensor.VerticalOffsetToPlayer : 0f;
            var speed = this.moveModule != null ? this.moveModule.MaxStableSpeed : DefaultMoveSpeed;
            var reach = Mathf.Max(0.5f, speed * StuckEscapePlanner.FullHopHangTime);
            var slot = this.slotOffsetVar != null ? this.slotOffsetVar.Value : 0f;
            var desiredX = target != null ? target.position.x + slot : this.transform.position.x;
            var deltaX = desiredX - this.transform.position.x;
            var moveSign = Mathf.Abs(deltaX) > 0.2f ? (deltaX > 0f ? 1 : -1) : 0;
            this.TrackProgress(moveSign, out var stalledSeconds, out var movedTowardGoal);

            var suppressed = UnityEngine.Time.time < this.suppressUntil ? this.suppressedEscape : StuckEscape.None;
            var geometry = this.Probe(moveSign, playerHeight, reach);

            return new StuckQuery
            {
                HasPlayerInAggro = inAggro,
                Grounded = grounded,
                AttackOverrideActive = this.motionModule != null && this.motionModule.IsOverrideActive,
                StalledSeconds = stalledSeconds,
                MovedTowardGoal = movedTowardGoal,
                HorizontalReach = reach,
                PlayerHeightAboveFeet = playerHeight,
                HasLowObstacle = geometry.HasLowObstacle,
                ObstacleTopAboveFeet = geometry.ObstacleTopAboveFeet,
                ObstacleHasLanding = geometry.ObstacleHasLanding,
                ObstacleTooTall = geometry.ObstacleTooTall,
                HasGap = geometry.HasGap,
                GapLandingInReach = geometry.GapLandingInReach,
                LandingDistance = geometry.LandingDistance,
                HasJumpableLip = geometry.HasJumpableLip,
                LipTopAboveFeet = geometry.LipTopAboveFeet,
                CeilingClearance = geometry.CeilingClearance,
                LandingRise = geometry.LandingRise,
                BodyHeight = this.BodyHeight,
                SuppressedEscape = suppressed,
            };
        }

        private void TrackProgress(int moveSign, out float stalledSeconds, out float movedTowardGoal)
        {
            var now = UnityEngine.Time.time;
            var x = this.transform.position.x;
            if (!this.windowReady)
            {
                this.windowStartTime = now;
                this.windowStartX = x;
                this.windowReady = true;
            }

            if (moveSign == 0)
            {
                stalledSeconds = now - this.windowStartTime;
                movedTowardGoal = 0f;
                return;
            }

            movedTowardGoal = (x - this.windowStartX) * moveSign;
            if (movedTowardGoal >= StuckEscapePlanner.StallMoveEpsilon)
            {
                this.windowStartTime = now;
                this.windowStartX = x;
                movedTowardGoal = StuckEscapePlanner.StallMoveEpsilon;
                stalledSeconds = 0f;
                return;
            }

            stalledSeconds = now - this.windowStartTime;
        }

        private ProbeResult Probe(int moveSign, float playerHeight, float reach)
        {
            var result = new ProbeResult
            {
                CeilingClearance = 99f,
            };

            if (this.motor == null)
            {
                return result;
            }

            var feet = this.motor.TransientPosition;
            result.CeilingClearance = this.MeasureCeiling(feet);
            var sign = moveSign != 0 ? moveSign : (this.movement != null ? this.movement.FacingSign : 1);
            this.ProbeDirection(feet, sign, playerHeight, reach, result.CeilingClearance, ref result);
            if (!result.HasJumpableLip
                && !result.HasLowObstacle
                && !result.ObstacleHasLanding
                && playerHeight >= StuckEscapePlanner.ElevatedHeight)
            {
                this.ProbeDirection(feet, -sign, playerHeight, reach, result.CeilingClearance, ref result);
            }

            this.EscapeCeiling = result.CeilingClearance;
            if (result.HasJumpableLip)
            {
                this.EscapeMoveSign = result.LipSign;
                this.EscapeRise = result.LipTopAboveFeet;
            }
            else if (result.HasGap && result.GapLandingInReach && result.LandingRise <= StuckEscapePlanner.MaxJumpUp)
            {
                this.EscapeMoveSign = result.GapSign;
                this.EscapeRise = result.LandingRise;
            }
            else if (result.ObstacleHasLanding || result.HasLowObstacle)
            {
                this.EscapeMoveSign = result.ObstacleSign;
                this.EscapeRise = result.ObstacleTopAboveFeet;
            }
            else
            {
                this.EscapeMoveSign = sign;
                this.EscapeRise = 0f;
            }

            return result;
        }

        private void ProbeDirection(Vector3 feet, int sign, float playerHeight, float reach, float ceiling, ref ProbeResult result)
        {
            var radius = this.BodyRadius;
            var forward = new Vector3(sign, 0f, 0f);
            var ahead = radius + 0.25f;
            var floorOrigin = feet + new Vector3(sign * ahead, 0.35f, 0f);
            if (!this.TryRay(floorOrigin, Vector3.down, 1.25f, out _))
            {
                result.HasGap = true;
                result.GapSign = sign;
                if (this.TryFindLanding(feet, sign, ahead, reach, out var landingDistance, out var landingRise))
                {
                    result.LandingDistance = landingDistance;
                    result.LandingRise = landingRise;
                    result.GapLandingInReach = landingDistance <= reach;
                    if (playerHeight >= StuckEscapePlanner.ElevatedHeight
                        && landingRise > StuckEscapePlanner.StepHeight
                        && landingRise <= StuckEscapePlanner.MaxJumpUp)
                    {
                        result.HasJumpableLip = true;
                        result.LipTopAboveFeet = landingRise;
                        result.LipSign = sign;
                    }
                    else if (landingRise > StuckEscapePlanner.MaxJumpUp
                        && landingRise <= StuckEscapePlanner.DoubleJumpUp
                        && !result.ObstacleHasLanding)
                    {
                        result.ObstacleHasLanding = true;
                        result.ObstacleTopAboveFeet = landingRise;
                        result.ObstacleTooTall = true;
                        result.ObstacleSign = sign;
                    }
                }
            }

            var faceOrigin = feet + new Vector3(0f, 0.25f, 0f);
            if (!this.TryRay(faceOrigin, forward, radius + 0.55f, out var face) || Mathf.Abs(face.normal.y) > 0.6f)
            {
                return;
            }

            var probeUp = Mathf.Min(8f, Mathf.Max(0.6f, ceiling - 0.3f));
            var topOrigin = new Vector3(face.point.x + (sign * 0.2f), feet.y + probeUp, feet.z);
            if (!this.TryRay(topOrigin, Vector3.down, probeUp + 0.5f, out var top) || top.normal.y < 0.5f)
            {
                result.ObstacleTooTall = true;
                result.ObstacleHasLanding = false;
                result.ObstacleTopAboveFeet = 0f;
                result.ObstacleSign = sign;
                return;
            }

            var rise = top.point.y - feet.y;
            if (rise > StuckEscapePlanner.MaxJumpUp)
            {
                result.ObstacleTooTall = true;
                result.ObstacleHasLanding = true;
                result.ObstacleTopAboveFeet = rise;
                result.ObstacleSign = sign;
                return;
            }

            if (rise <= StuckEscapePlanner.StepHeight)
            {
                return;
            }

            result.HasLowObstacle = true;
            result.ObstacleHasLanding = true;
            result.ObstacleTopAboveFeet = rise;
            result.ObstacleSign = sign;
            if (playerHeight >= StuckEscapePlanner.ElevatedHeight)
            {
                result.HasJumpableLip = true;
                result.LipTopAboveFeet = rise;
                result.LipSign = sign;
            }
        }

        private bool TryFindLanding(
            Vector3 feet,
            int sign,
            float startDistance,
            float reach,
            out float landingDistance,
            out float landingRise)
        {
            landingDistance = 0f;
            landingRise = 0f;
            var step = 0.25f;
            for (var distance = startDistance + step; distance <= reach + 0.01f; distance += step)
            {
                var origin = feet + new Vector3(sign * distance, 2.5f, 0f);
                if (!this.TryRay(origin, Vector3.down, 4f, out var hit) || hit.normal.y < 0.5f)
                {
                    continue;
                }

                landingDistance = distance;
                landingRise = hit.point.y - feet.y;
                return true;
            }

            return false;
        }

        private float MeasureCeiling(Vector3 feet)
        {
            var origin = feet + new Vector3(0f, 0.2f, 0f);
            if (this.TryRay(origin, Vector3.up, 8f, out var hit))
            {
                return hit.distance;
            }

            return 99f;
        }

        private float BodyRadius
        {
            get
            {
                if (this.motor != null && this.motor.Capsule != null)
                {
                    return this.motor.Capsule.radius;
                }

                var capsule = this.GetComponent<CapsuleCollider>();
                return capsule != null ? capsule.radius : 0.35f;
            }
        }

        private bool TryRay(Vector3 origin, Vector3 direction, float distance, out RaycastHit best)
        {
            var hits = Physics.RaycastAll(origin, direction, distance, ~0, QueryTriggerInteraction.Ignore);
            best = default;
            var found = false;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < hits.Length; i++)
            {
                var collider = hits[i].collider;
                if (collider == null
                    || collider.transform.root == this.transform.root
                    || collider.GetComponentInParent<IHasHealth>() != null
                    || collider.GetComponentInParent<KinematicCharacterController.KinematicCharacterMotor>() != null)
                {
                    continue;
                }

                if (hits[i].distance < bestDistance)
                {
                    bestDistance = hits[i].distance;
                    best = hits[i];
                    found = true;
                }
            }

            return found;
        }

        private void WriteBlackboard()
        {
            this.EnsureBlackboardBindings();
            if (this.isStuckVar != null)
            {
                this.isStuckVar.Value = this.Assessment.IsStuck;
            }

            if (this.stuckEscapeVar != null)
            {
                this.stuckEscapeVar.Value = this.Assessment.Escape;
            }
        }

        private void EnsureBlackboardBindings()
        {
            if (this.behaviorAgent == null)
            {
                return;
            }

            var current = this.behaviorAgent.BlackboardReference;
            if (current == null || ReferenceEquals(this.boundBlackboard, current))
            {
                if (current != null && this.aggroRangeVar == null)
                {
                    this.Bind(current);
                }

                return;
            }

            this.Bind(current);
        }

        private void Bind(BlackboardReference current)
        {
            this.boundBlackboard = current;
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.IsStuck, out this.isStuckVar);
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.StuckEscape, out this.stuckEscapeVar);
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.AggroDetectionRange, out this.aggroRangeVar);
            PlayerTargetSensor.TryBindVariable(this.behaviorAgent, AIBlackboardVariableNames.AssignedSlotOffset, out this.slotOffsetVar);
        }

        private struct ProbeResult
        {
            public bool HasLowObstacle;
            public float ObstacleTopAboveFeet;
            public bool ObstacleHasLanding;
            public bool ObstacleTooTall;
            public int ObstacleSign;
            public bool HasGap;
            public bool GapLandingInReach;
            public float LandingDistance;
            public float LandingRise;
            public int GapSign;
            public bool HasJumpableLip;
            public float LipTopAboveFeet;
            public int LipSign;
            public float CeilingClearance;
        }
    }
}

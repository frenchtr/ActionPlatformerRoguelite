using System.Collections.Generic;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    [RequireComponent(typeof(KinematicCharacterMotor))]
    public class CharacterMovementController : MonoBehaviour, ICharacterController
    {
        [SerializeField]
        private Vector3 gravity = new(0f, -30f, 0f);

        [SerializeField]
        private KinematicCharacterMotor motor;
        [SerializeField]
        private CharacterCommandSource input;
        [SerializeField]
        private Transform meshRoot;
        [SerializeField]
        private bool ignoreOtherCharacterMotors;
        [SerializeField]
        private bool ignoreDamageableColliders;
        [SerializeField]
        private CharacterModule[] modules;

        private static readonly float[] LedgeProbePastRadii =
        {
            LedgeSlotAssist.ProbePastRadiusNear,
            LedgeSlotAssist.ProbePastRadiusFar,
        };

        private static readonly float[] LedgeClearanceHeights = { 0.35f, 1f, 1.6f };

        private readonly RaycastHit[] ledgeProbeHits = new RaycastHit[8];

        private int facingSign = 1;
        private bool canWallJump;
        private Vector3 wallNormal;
        private bool hasWallContact;
        private Vector3 wallContactNormal;
        private bool hasQueuedTeleport;
        private Vector3 queuedTeleportPosition;
        private float ledgeAssistMoveX;
        private bool ledgeEscapeConsumedThisAirborne;
        private readonly CharacterStateMachine stateMachine = new();
        private bool machineStarted;

        /// <summary>
        /// Optional player assist: commit onto a cleared lip instead of falling back into a
        /// narrow floor slot. Defaults off — mid-air <c>SetPosition</c> reads as teleporting
        /// in combat arenas. Opt in from tests or tooling; AI always leaves this disabled.
        /// </summary>
        public bool LedgeSlotAssistEnabled { get; set; }

        public int FacingSign => this.facingSign;

        public CharacterCommandSource CommandSource => this.input;

        public void SetCommandSource(CharacterCommandSource source)
        {
            this.input = source;
        }

        public CharacterMotorSnapshot CaptureMotorSnapshot()
        {
            if (this.motor == null)
            {
                return default;
            }

            return this.ReadMotor();
        }

        public KinematicCharacterMotor Motor => this.motor;

        public Vector3 Gravity => this.gravity;

        public bool CanWallJump => this.canWallJump;

        public bool IgnoreOtherCharacterMotors
        {
            get => this.ignoreOtherCharacterMotors;
            set => this.ignoreOtherCharacterMotors = value;
        }

        /// <summary>
        /// Dash sets this for the duration of a dash. Movement already ignores other
        /// <see cref="IHasHealth"/> colliders, so clearing it leaves body blocking off.
        /// </summary>
        public bool IgnoreDamageableColliders
        {
            get => this.ignoreDamageableColliders;
            set => this.ignoreDamageableColliders = value;
        }

        public void SetFacingSign(int sign)
        {
            if (sign == 0)
            {
                return;
            }

            this.facingSign = sign > 0 ? 1 : -1;
            this.ApplyFacing();
        }

        public void QueueTeleport(Vector3 position)
        {
            this.hasQueuedTeleport = true;
            this.queuedTeleportPosition = position;
        }

        private void Awake()
        {
            if (this.motor == null)
            {
                this.motor = this.GetComponent<KinematicCharacterMotor>();
            }

            this.motor.CharacterController = this;
            // KCC Awake leaves InitialTickPosition at (0,0,0), which causes LateUpdate interpolation
            // to sweep newly spawned characters from world origin on their spawn frame.
            this.motor.InitialTickPosition = this.transform.position;
            this.motor.InitialTickRotation = this.transform.rotation;

            // Always rediscover modules. A serialized modules[] baked before a component
            // became a CharacterModule (e.g. AbilityCasterModule) would otherwise
            // permanently omit it.
            this.modules = this.GetComponents<CharacterModule>();
            this.RegisterModules();
        }

        private void RegisterModules()
        {
            if (this.modules == null)
            {
                return;
            }

            for (var i = 0; i < this.modules.Length; i++)
            {
                var module = this.modules[i];
                if (module is LocomotionModule && module.isActiveAndEnabled)
                {
                    module.Register(this.stateMachine);
                }
            }

            for (var i = 0; i < this.modules.Length; i++)
            {
                var module = this.modules[i];
                if (module == null || !module.isActiveAndEnabled || module is LocomotionModule)
                {
                    continue;
                }

                module.Register(this.stateMachine);
            }
        }

        public static void Simulate(
            CharacterSimulationContext context,
            CharacterStateMachine stateMachine,
            Vector3 gravity,
            ref Vector3 velocity)
        {
            context.ApplyGravity = false;
            context.StateMachine = stateMachine;
            stateMachine.Tick(context, ref velocity);

            if (context.ApplyGravity && !context.SuppressGravity)
            {
                velocity += gravity * context.DeltaTime;
            }
        }

        public static void Simulate(
            CharacterSimulationContext context,
            IReadOnlyList<CharacterModule> modules,
            Vector3 gravity,
            ref Vector3 velocity)
        {
            var ordered = new List<CharacterModule>();
            if (modules != null)
            {
                foreach (var module in modules)
                {
                    if (module != null && module.isActiveAndEnabled)
                    {
                        ordered.Add(module);
                    }
                }
            }

            ordered.Sort((a, b) => a.Priority.CompareTo(b.Priority));

            foreach (var module in ordered)
            {
                module.BeforeUpdate(context);
            }

            foreach (var t in ordered)
            {
                t.ContributeVelocity(context, ref velocity);
            }

            if (!context.SuppressGravity && !context.Motor.IsStableOnGround)
            {
                velocity += gravity * context.DeltaTime;
            }

            foreach (var t in ordered)
            {
                t.AfterUpdate(context);
            }
        }

        public void BeforeCharacterUpdate(float deltaTime)
        {
            if (this.hasQueuedTeleport && this.motor != null)
            {
                this.motor.SetPosition(this.queuedTeleportPosition);
                this.hasQueuedTeleport = false;
            }
        }

        public void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            currentRotation = Quaternion.identity;
        }

        public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            var command = this.input != null && this.input.isActiveAndEnabled ? this.input.Consume() : default;
            this.ledgeAssistMoveX = command.MoveX;
            var context = new CharacterSimulationContext
            {
                Command = command,
                Motor = this.ReadMotor(),
                DeltaTime = deltaTime,
                FacingSign = this.facingSign,
                StateMachine = this.stateMachine,
            };

            if (this.stateMachine.Locomotion != null)
            {
                this.SimulateWithLocomotionStateMachine(context, ref currentVelocity);
            }
            else
            {
                Simulate(context, this.modules, this.gravity, ref currentVelocity);
            }

            this.canWallJump = false;
            this.hasWallContact = false;

            if (context.UngroundRequested)
            {
                this.motor.ForceUnground();
            }

            if (!context.LockFacing && Mathf.Abs(command.MoveX) > 0.01f)
            {
                context.FacingSign = command.MoveX > 0f ? 1 : -1;
            }

            if (context.FacingSign != 0)
            {
                this.facingSign = context.FacingSign;
            }

            this.ApplyFacing();
        }

        private void SimulateWithLocomotionStateMachine(CharacterSimulationContext context, ref Vector3 velocity)
        {
            var ordered = OrderedModules(this.modules);
            for (var i = 0; i < ordered.Count; i++)
            {
                if (ordered[i] is LocomotionModule locomotion)
                {
                    locomotion.RefreshSpeeds();
                }

                ordered[i].BeforeUpdate(context);
            }

            if (!this.machineStarted)
            {
                this.stateMachine.Start(context);
                this.machineStarted = true;
            }

            Simulate(context, this.stateMachine, this.gravity, ref velocity);

            for (var i = 0; i < ordered.Count; i++)
            {
                var module = ordered[i];
                if (module is MoveModule or JumpModule or DashModule or LocomotionModule)
                {
                    continue;
                }

                module.ContributeVelocity(context, ref velocity);
            }

            for (var i = 0; i < ordered.Count; i++)
            {
                ordered[i].AfterUpdate(context);
            }
        }

        private static System.Collections.Generic.List<CharacterModule> OrderedModules(System.Collections.Generic.IReadOnlyList<CharacterModule> modules)
        {
            var ordered = new System.Collections.Generic.List<CharacterModule>();
            if (modules == null)
            {
                return ordered;
            }

            for (var i = 0; i < modules.Count; i++)
            {
                var module = modules[i];
                if (module != null && module.isActiveAndEnabled)
                {
                    ordered.Add(module);
                }
            }

            ordered.Sort((a, b) => a.Priority.CompareTo(b.Priority));
            return ordered;
        }

        public void PostGroundingUpdate(float deltaTime)
        {
        }

        public void AfterCharacterUpdate(float deltaTime)
        {
            this.TryApplyLedgeSlotAssist();
        }

        private void TryApplyLedgeSlotAssist()
        {
            if (!this.LedgeSlotAssistEnabled || this.motor == null || this.motor.Capsule == null)
            {
                return;
            }

            if (this.motor.GroundingStatus.IsStableOnGround && !this.motor.MustUnground())
            {
                this.ledgeEscapeConsumedThisAirborne = false;
                return;
            }

            // One commit per hop — repeated SetPosition beside arena lips reads as teleport skipping.
            if (this.ledgeEscapeConsumedThisAirborne)
            {
                return;
            }

            var feet = this.motor.TransientPosition;
            var radius = this.motor.Capsule.radius;
            var center = this.ProbeDown(
                feet,
                0f,
                LedgeSlotAssist.MaxFeetAboveLedge + LedgeSlotAssist.CenterProbeDepth);
            var leftFound = this.TryFindLedge(feet, radius, -1, center, out var leftOffset);
            var rightFound = this.TryFindLedge(feet, radius, 1, center, out var rightOffset);
            var direction = LedgeSlotAssist.ChooseDirection(
                this.ledgeAssistMoveX,
                this.motor.BaseVelocity.x,
                this.facingSign,
                leftFound,
                rightFound);
            if (direction == 0)
            {
                return;
            }

            var offset = direction < 0 ? leftOffset : rightOffset;
            if (offset <= 0f)
            {
                return;
            }

            var target = feet;
            target.x += direction * offset;
            if (!this.LateralMoveIsClear(feet, target.x - feet.x))
            {
                return;
            }

            var velocity = this.motor.BaseVelocity;
            if (velocity.x * direction < LedgeSlotAssist.OntoLedgeSpeed)
            {
                velocity.x = direction * LedgeSlotAssist.OntoLedgeSpeed;
                this.motor.BaseVelocity = velocity;
            }

            this.motor.SetPosition(target);
            this.ledgeEscapeConsumedThisAirborne = true;
        }

        private bool TryFindLedge(
            Vector3 feet,
            float radius,
            int direction,
            LedgeSlotAssist.Probe center,
            out float offset)
        {
            for (var i = 0; i < LedgeProbePastRadii.Length; i++)
            {
                offset = radius + LedgeProbePastRadii[i];
                var side = this.ProbeDown(feet, direction * offset, LedgeSlotAssist.MaxFeetAboveLedge + 0.3f);
                if (LedgeSlotAssist.IsMountableLedge(feet.y, center, side))
                {
                    return true;
                }
            }

            offset = 0f;
            return false;
        }

        private LedgeSlotAssist.Probe ProbeDown(Vector3 feet, float offsetX, float distance)
        {
            var origin = feet + new Vector3(offsetX, 0.08f, 0f);
            var count = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                this.ledgeProbeHits,
                distance,
                this.ProbeMask,
                QueryTriggerInteraction.Ignore);

            var bestDistance = float.PositiveInfinity;
            var found = false;
            var surfaceY = 0f;
            var normalY = 0f;
            for (var i = 0; i < count; i++)
            {
                var hit = this.ledgeProbeHits[i];
                if (!this.IsLedgeProbeHit(hit) || hit.distance >= bestDistance || hit.point.y > feet.y + 0.02f)
                {
                    continue;
                }

                bestDistance = hit.distance;
                found = true;
                surfaceY = hit.point.y;
                normalY = hit.normal.y;
            }

            return new LedgeSlotAssist.Probe
            {
                Hit = found,
                SurfaceY = surfaceY,
                NormalY = normalY,
            };
        }

        private bool LateralMoveIsClear(Vector3 feet, float deltaX)
        {
            if (Mathf.Abs(deltaX) <= 0.0001f)
            {
                return true;
            }

            var direction = deltaX > 0f ? Vector3.right : Vector3.left;
            var distance = Mathf.Abs(deltaX);
            for (var h = 0; h < LedgeClearanceHeights.Length; h++)
            {
                var origin = feet + (Vector3.up * LedgeClearanceHeights[h]);
                var count = Physics.RaycastNonAlloc(
                    origin,
                    direction,
                    this.ledgeProbeHits,
                    distance,
                    this.ProbeMask,
                    QueryTriggerInteraction.Ignore);
                for (var i = 0; i < count; i++)
                {
                    if (this.IsLedgeProbeHit(this.ledgeProbeHits[i]))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private bool IsLedgeProbeHit(RaycastHit hit)
        {
            if (hit.collider == null || hit.collider == this.motor.Capsule)
            {
                return false;
            }

            return hit.collider.GetComponentInParent<KinematicCharacterMotor>() == null;
        }

        private int ProbeMask => this.motor.CollidableLayers.value == 0
            ? Physics.DefaultRaycastLayers
            : this.motor.CollidableLayers.value;

        public bool IsColliderValidForCollisions(Collider coll)
        {
            if (coll == null)
            {
                return true;
            }

            // KCC already drops this motor's own capsule. Other character bodies,
            // including health colliders with no motor, never block movement.
            if (coll.GetComponentInParent<KinematicCharacterMotor>() != null)
            {
                return false;
            }

            if (coll.GetComponentInParent<IHasHealth>() != null)
            {
                return false;
            }

            return true;
        }

        public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport)
        {
        }

        public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport)
        {
            if (!hitStabilityReport.IsStable && Mathf.Abs(hitNormal.x) > 0.5f)
            {
                this.hasWallContact = true;
                this.wallContactNormal = hitNormal;
            }

            if (this.motor.GroundingStatus.IsStableOnGround || hitStabilityReport.IsStable)
            {
                return;
            }

            this.canWallJump = true;
            this.wallNormal = hitNormal;
        }

        public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport)
        {
        }

        public void OnDiscreteCollisionDetected(Collider hitCollider)
        {
        }

        private CharacterMotorSnapshot ReadMotor()
        {
            var grounding = this.motor.GroundingStatus;
            return new CharacterMotorSnapshot
            {
                IsStableOnGround = grounding.IsStableOnGround,
                FoundAnyGround = grounding.FoundAnyGround,
                CharacterUp = this.motor.CharacterUp,
                GroundNormal = grounding.GroundNormal,
                CanWallJump = this.canWallJump,
                WallNormal = this.wallNormal,
                HasWallContact = this.hasWallContact,
                WallContactNormal = this.wallContactNormal,
            };
        }

        private void ApplyFacing()
        {
            if (this.meshRoot == null)
            {
                return;
            }

            var scale = this.meshRoot.localScale;
            var magnitude = Mathf.Abs(scale.x);
            if (magnitude < 0.0001f)
            {
                magnitude = 1f;
            }

            scale.x = this.facingSign * magnitude;
            this.meshRoot.localScale = scale;
        }
    }
}

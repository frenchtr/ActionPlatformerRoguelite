using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public sealed class IdleState : CharacterState
    {
        private readonly MoveHelper move;

        public IdleState(MoveHelper move)
        {
            this.move = move;
        }

        public override void Update(CharacterSimulationContext context, ref Vector3 velocity)
        {
            this.move.ApplyGroundMovement(context, ref velocity);
            this.move.TryApplyJumpImpulse(context, ref velocity);
        }
    }

    public sealed class MovingState : CharacterState
    {
        private readonly MoveHelper move;

        public MovingState(MoveHelper move)
        {
            this.move = move;
        }

        public override void Update(CharacterSimulationContext context, ref Vector3 velocity)
        {
            this.move.ApplyGroundMovement(context, ref velocity);
            this.move.TryApplyJumpImpulse(context, ref velocity);
        }
    }

    public sealed class RisingState : CharacterState
    {
        private readonly MoveHelper move;

        public RisingState(MoveHelper move)
        {
            this.move = move;
        }

        public override void Update(CharacterSimulationContext context, ref Vector3 velocity)
        {
            this.move.TryApplyJumpImpulse(context, ref velocity);
            this.move.ApplyAirMovement(context, ref velocity);
        }
    }

    public sealed class FallingState : CharacterState
    {
        private readonly MoveHelper move;

        public FallingState(MoveHelper move)
        {
            this.move = move;
        }

        public override void Update(CharacterSimulationContext context, ref Vector3 velocity)
        {
            this.move.TryApplyJumpImpulse(context, ref velocity);
            this.move.ApplyAirMovement(context, ref velocity);
        }
    }

    public sealed class GroundedState : CompositeCharacterState
    {
        public IdleState Idle { get; }
        public MovingState Moving { get; }

        public GroundedState(MoveHelper move)
        {
            this.Idle = new IdleState(move);
            this.Moving = new MovingState(move);
            this.Idle.SetParent(this);
            this.Moving.SetParent(this);
        }

        public override void EvaluateTransitions(CharacterSimulationContext context, ref Vector3 velocity)
        {
            var machine = context.StateMachine;
            if (machine == null || !machine.IsUnder(this))
            {
                return;
            }

            var wantsMove = Mathf.Abs(context.Command.MoveX) > 0.01f;
            var target = wantsMove ? (CharacterState)this.Moving : this.Idle;
            if (!ReferenceEquals(machine.ActiveLeaf, target))
            {
                machine.TransitionTo(target, context);
            }
        }
    }

    public sealed class AirborneState : CompositeCharacterState
    {
        public RisingState Rising { get; }
        public FallingState Falling { get; }

        public AirborneState(MoveHelper move)
        {
            this.Rising = new RisingState(move);
            this.Falling = new FallingState(move);
            this.Rising.SetParent(this);
            this.Falling.SetParent(this);
        }

        public CharacterState SelectChildForVelocity(float velocityY)
        {
            return velocityY > 0f ? this.Rising : this.Falling;
        }

        public override void EvaluateTransitions(CharacterSimulationContext context, ref Vector3 velocity)
        {
            var machine = context.StateMachine;
            if (machine == null || !machine.IsUnder(this))
            {
                return;
            }

            var target = this.SelectChildForVelocity(velocity.y);
            if (!ReferenceEquals(machine.ActiveLeaf, target))
            {
                machine.TransitionTo(target, context);
            }
        }
    }

    public sealed class LocomotionState : CompositeCharacterState
    {
        public GroundedState Grounded { get; }
        public AirborneState Airborne { get; }
        public DashState Dash { get; private set; }
        public MoveHelper Move { get; }

        public LocomotionState(MoveHelper move)
        {
            this.Move = move;
            this.Grounded = new GroundedState(move);
            this.Airborne = new AirborneState(move);
            this.Grounded.SetParent(this);
            this.Airborne.SetParent(this);
        }

        public void SetDash(DashState dash)
        {
            this.Dash = dash;
            dash.SetParent(this);
        }

        public CharacterState SelectInitialLeaf(CharacterSimulationContext context)
        {
            if (context.Motor.IsStableOnGround)
            {
                return this.SelectGroundedLeaf(context);
            }

            return this.Airborne.SelectChildForVelocity(0f);
        }

        public override void EvaluateTransitions(CharacterSimulationContext context, ref Vector3 velocity)
        {
            var machine = context.StateMachine;
            if (machine == null)
            {
                return;
            }

            if (this.Dash != null && machine.IsIn<DashState>())
            {
                if (this.Dash.IsFinished)
                {
                    var next = context.Motor.IsStableOnGround
                        ? this.SelectGroundedLeaf(context)
                        : this.Airborne.SelectChildForVelocity(velocity.y);
                    machine.TransitionTo(next, context);
                }

                return;
            }

            if (this.Dash != null && context.DashRequested && this.Dash.CanEnter(context))
            {
                machine.TransitionTo(this.Dash, context);
                // Interrupts must take effect this tick; leaf Update already ran for the prior state.
                this.Dash.Update(context, ref velocity);
                return;
            }

            if (context.Motor.IsStableOnGround && !context.UngroundRequested)
            {
                if (!machine.IsUnder(this.Grounded))
                {
                    machine.TransitionTo(this.SelectGroundedLeaf(context), context);
                }
                else
                {
                    this.Grounded.EvaluateTransitions(context, ref velocity);
                }

                return;
            }

            if (!machine.IsUnder(this.Airborne))
            {
                var airborneLeaf = context.JumpApplied
                    ? this.Airborne.Rising
                    : this.Airborne.SelectChildForVelocity(velocity.y);
                machine.TransitionTo(airborneLeaf, context);
            }
            else
            {
                this.Airborne.EvaluateTransitions(context, ref velocity);
            }
        }

        private CharacterState SelectGroundedLeaf(CharacterSimulationContext context)
        {
            return Mathf.Abs(context.Command.MoveX) > 0.01f
                ? this.Grounded.Moving
                : this.Grounded.Idle;
        }
    }
}

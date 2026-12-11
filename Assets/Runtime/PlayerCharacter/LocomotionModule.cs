using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class LocomotionModule : CharacterModule
    {
        public float MaxStableSpeed = 8f;
        public float StableMovementSharpness = 15f;
        public float AirAcceleration = 40f;

        private MoveHelper move;
        private bool registered;

        public LocomotionState Locomotion { get; private set; }

        public override void Register(CharacterStateMachine machine)
        {
            if (this.registered)
            {
                return;
            }

            this.registered = true;
            this.move = new MoveHelper
            {
                MaxStableSpeed = this.MaxStableSpeed,
                StableMovementSharpness = this.StableMovementSharpness,
                AirAcceleration = this.AirAcceleration,
            };

            this.Locomotion = new LocomotionState(this.move);
            machine.SetLocomotion(this.Locomotion);
            this.RefreshSpeeds();
        }

        public void RefreshSpeeds()
        {
            if (this.move == null)
            {
                return;
            }

            var moveModule = this.GetComponent<MoveModule>();
            if (moveModule != null && moveModule.isActiveAndEnabled)
            {
                this.move.MaxStableSpeed = moveModule.MoveSpeed != null
                    ? moveModule.MoveSpeed.Value
                    : moveModule.MaxStableSpeed;
                this.move.StableMovementSharpness = moveModule.StableMovementSharpness;
                this.move.AirAcceleration = moveModule.AirAcceleration;
                return;
            }

            this.move.MaxStableSpeed = this.MaxStableSpeed;
            this.move.StableMovementSharpness = this.StableMovementSharpness;
            this.move.AirAcceleration = this.AirAcceleration;
        }
    }
}

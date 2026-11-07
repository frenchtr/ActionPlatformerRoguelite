using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class LocomotionModule : CharacterModule
    {
        public float MaxStableSpeed = 8f;
        public float StableMovementSharpness = 15f;
        public float AirAcceleration = 40f;

        public LocomotionState Locomotion { get; private set; }

        public override void Register(CharacterStateMachine machine)
        {
            var move = new MoveHelper
            {
                MaxStableSpeed = this.MaxStableSpeed,
                StableMovementSharpness = this.StableMovementSharpness,
                AirAcceleration = this.AirAcceleration,
            };

            this.Locomotion = new LocomotionState(move);
            machine.SetLocomotion(this.Locomotion);
        }
    }
}

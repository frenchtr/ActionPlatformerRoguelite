using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public struct CharacterMotorSnapshot
    {
        public bool IsStableOnGround;
        public bool FoundAnyGround;
        public Vector3 CharacterUp;
        public Vector3 GroundNormal;
        public bool CanWallJump;
        public Vector3 WallNormal;
        public bool HasWallContact;
        public Vector3 WallContactNormal;
    }

    public sealed class CharacterSimulationContext
    {
        public CharacterCommand Command;
        public CharacterMotorSnapshot Motor;
        public float DeltaTime;
        public bool SuppressLocomotion;
        public bool SuppressGravity;
        /// <summary>Set by <see cref="ParryModule"/> when Attack was consumed as a successful deflect.</summary>
        public bool SuppressAttack;
        /// <summary>True for the whole weapon cast. Dash, jump, backstep, and locomotion yield.</summary>
        public bool AttackCommitted;
        public bool UngroundRequested;
        public int FacingSign = 1;
        public bool LockFacing;
    }
}

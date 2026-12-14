using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// How much of the equipped weapon cast a defensive verb ends this step.
    /// Dash and backstep spend the whole cast. Jump and block leave an active hit running.
    /// </summary>
    public enum WeaponCastCancel
    {
        None = 0,
        Startup = 1,
        All = 2,
    }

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

        /// <summary>
        /// Set by a defensive module before <c>WeaponModule</c> ticks, so the cast ends
        /// the same step the verb is accepted.
        /// </summary>
        public WeaponCastCancel CancelWeaponCast;

        public bool UngroundRequested;
        public int FacingSign = 1;
        public bool LockFacing;

        public void RequestWeaponCastCancel(WeaponCastCancel cancel)
        {
            if (cancel > this.CancelWeaponCast)
            {
                this.CancelWeaponCast = cancel;
            }
        }
    }
}

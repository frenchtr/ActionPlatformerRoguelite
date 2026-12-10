namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public struct CharacterCommand
    {
        public float MoveX;
        /// <summary>Vertical aim tilt in [-1, 1]. W/S, arrows, and left-stick Y feed this.</summary>
        public float AimY;
        public bool JumpDown;
        public bool JumpHeld;
        public bool DashDown;
        /// <summary>Edge: Backstep pressed this consume. Retreat opposite facing.</summary>
        public bool BackstepDown;
        public bool AttackDown;
        /// <summary>Level: Attack held. A hold past the weapon threshold is the heavy swing.</summary>
        public bool AttackHeld;
        /// <summary>Edge: Attack released this consume. A release before the hold threshold is the light swing. Input lock does not set this.</summary>
        public bool AttackReleased;
        public bool AbilityDown;
        public bool AbilityHeld;
        /// <summary>Edge: Block pressed this consume. Used by APR-145 timed-block arming.</summary>
        public bool BlockDown;
        /// <summary>Level: Block held. Hold-block chip mitigation (APR-144) keys off this.</summary>
        public bool BlockHeld;
        /// <summary>Edge: Interact pressed this consume. Shop and rest read it from the command source.</summary>
        public bool InteractDown;
    }
}

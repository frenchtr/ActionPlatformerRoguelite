namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public struct CharacterCommand
    {
        public float MoveX;
        /// <summary>Vertical aim tilt in [-1, 1]. W/S, arrows, and left-stick Y feed this.</summary>
        public float AimY;
        public bool JumpDown;
        public bool JumpHeld;
        /// <summary>Edge: Advance pressed this consume. Forward footwork (APR-264).</summary>
        public bool AdvanceDown;
        /// <summary>Edge: Backstep pressed this consume. Retreat opposite facing.</summary>
        public bool BackstepDown;
        public bool AttackDown;
        /// <summary>Level: Attack is held. The equipped weapon decides what a hold does.</summary>
        public bool AttackHeld;
        /// <summary>Edge: Attack released this consume. A swing weapon releases into its light swing. Input lock does not set this.</summary>
        public bool AttackReleased;
        /// <summary>Latched when gameplay input locks during a hold. Drop the pending attack and do not fire.</summary>
        public bool AttackCancelled;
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

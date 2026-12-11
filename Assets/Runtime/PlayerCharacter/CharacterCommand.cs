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
        /// <summary>Level: Attack is held. A raised bow draws and charges while this stays set, and looses when it releases. A swing weapon holds for its heavy.</summary>
        public bool AttackHeld;
        /// <summary>Edge: Attack released this consume. A swing weapon releases into its light swing. Input lock does not set this.</summary>
        public bool AttackReleased;
        /// <summary>Latched when gameplay input locks during a hold. Drop the pending attack and do not fire.</summary>
        public bool AttackCancelled;
        public bool AbilityDown;
        public bool AbilityHeld;
        /// <summary>Edge: Block pressed this consume. Used by APR-145 timed-block arming.</summary>
        public bool BlockDown;
        /// <summary>Level: Block held. A bow stays raised while this stays set. Releasing it lowers the bow, even mid-draw.</summary>
        public bool BlockHeld;
        /// <summary>Edge: Interact pressed this consume. Shop and rest read it from the command source.</summary>
        public bool InteractDown;
    }
}

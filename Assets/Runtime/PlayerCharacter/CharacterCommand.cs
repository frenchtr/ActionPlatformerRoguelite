namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public struct CharacterCommand
    {
        public float MoveX;
        public bool JumpDown;
        public bool JumpHeld;
        public bool DashDown;
        public bool AttackDown;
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

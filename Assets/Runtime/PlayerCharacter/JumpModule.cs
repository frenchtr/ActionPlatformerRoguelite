namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class JumpModule : CharacterModule
    {
        public float JumpSpeed = 12f;
        public float AirJumpSpeed = 12f;
        public float WallJumpUpSpeed = 12f;
        public float WallJumpPushSpeed = 10f;
        public int MaxAirJumps = 1;
        public float CoyoteTime = 0.1f;
        public float BufferTime = 0.1f;
        public float JumpCutMultiplier = 0.5f;

        public override void Register(CharacterStateMachine machine)
        {
            machine.AddCapability(new JumpCapability(this));
        }
    }
}

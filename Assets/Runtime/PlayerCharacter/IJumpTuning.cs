namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public interface IJumpTuning
    {
        float JumpSpeed { get; set; }

        float AirJumpSpeed { get; set; }

        int MaxAirJumps { get; set; }

        float WallJumpUpSpeed { get; set; }

        float WallJumpPushSpeed { get; set; }

        float CoyoteTime { get; set; }

        float BufferTime { get; set; }

        float JumpCutMultiplier { get; set; }

        void ResetTuning();
    }
}
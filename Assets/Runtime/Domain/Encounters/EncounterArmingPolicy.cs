namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// How a host decides to leave dormancy. Read from the host when the message runs.
    /// </summary>
    public struct EncounterArmingPolicy
    {
        public bool StartOnEnable { get; set; }

        public bool ListenForEnter { get; set; }

        public bool UnlockOnImmediateStart { get; set; }

        public int SettleFramesBeforeInsideCheck { get; set; }

        public bool ArmWhenRoomMissing { get; set; }
    }
}

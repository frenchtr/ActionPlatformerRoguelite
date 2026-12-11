namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors
{
    public readonly struct DoorLockedSignal
    {
        public ILockable Target { get; init; }
    }
}

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors
{
    public readonly struct DoorLockedSignal
    {
        public ILockable Target { get; init; }
    }
}

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors
{
    public readonly struct DoorUnlockedSignal
    {
        public ILockable Target { get; init; }
    }
}

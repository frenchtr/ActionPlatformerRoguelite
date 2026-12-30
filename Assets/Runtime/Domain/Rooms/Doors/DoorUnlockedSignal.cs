using TravisRFrench.ActionPlatformerRoguelite.Domain.Environments.Doors;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors
{
    public readonly struct DoorUnlockedSignal
    {
        public ILockable Target { get; init; }
    }
}

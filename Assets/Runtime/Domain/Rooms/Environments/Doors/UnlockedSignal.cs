using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors
{
    public readonly struct UnlockedSignal
    {
        public ILockable Lockable { get; init; }
    }
}

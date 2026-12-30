using TravisRFrench.ActionPlatformerRoguelite.Domain.Environments.Doors;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors
{
    public readonly struct DoorClosedSignal
    {
        public IOpenable Target { get; init; }
    }
}

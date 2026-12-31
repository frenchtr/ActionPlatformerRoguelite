namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors
{
    public readonly struct DoorOpenedSignal
    {
        public IOpenable Target { get; init; }
    }
}

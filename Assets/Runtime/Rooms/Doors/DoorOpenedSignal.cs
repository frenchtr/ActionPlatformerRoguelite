namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors
{
    public readonly struct DoorOpenedSignal
    {
        public IOpenable Target { get; init; }
    }
}

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors
{
    public readonly struct DoorClosedSignal
    {
        public IOpenable Target { get; init; }
    }
}

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors
{
    /// <summary>
    /// Published when a door begins opening (motion start), before the leaf tween completes.
    /// </summary>
    public readonly struct DoorOpeningSignal
    {
        public IOpenable Target { get; init; }
    }
}

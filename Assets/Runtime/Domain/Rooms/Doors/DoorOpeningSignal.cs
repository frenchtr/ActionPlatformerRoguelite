using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors
{
    /// <summary>
    /// Published when a door begins opening (motion start), before the leaf tween completes.
    /// </summary>
    public readonly struct DoorOpeningSignal
    {
        public IOpenable Target { get; init; }
    }
}

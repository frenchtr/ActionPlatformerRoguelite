using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors
{
    /// <summary>
    /// Published when a door begins closing (motion start), before the leaf tween completes.
    /// </summary>
    public readonly struct DoorClosingSignal
    {
        public IOpenable Target { get; init; }
    }
}

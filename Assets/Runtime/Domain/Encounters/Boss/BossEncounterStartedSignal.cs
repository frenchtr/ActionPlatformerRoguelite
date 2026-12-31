using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss
{
    /// <summary>
    /// Domain event: the boss fight has begun. Published once the boss is armed and the player
    /// is inside the boss room, not when the boss merely spawns or loads in.
    /// </summary>
    public readonly struct BossEncounterStartedSignal
    {
        public string RoomId { get; init; }
        public IHasHealth Boss { get; init; }
        public string BossName { get; init; }
    }
}

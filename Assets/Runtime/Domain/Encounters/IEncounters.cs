using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Encounters owner. Arms and clears Horde, Elite, and Boss challenges.
    /// Spawn tables and directors stay inside Encounters.
    /// </summary>
    public interface IEncounters
    {
        void Arm(IRoomIdentity room);

        bool TryClear(string roomId);

        bool IsCleared(string roomId);
    }
}

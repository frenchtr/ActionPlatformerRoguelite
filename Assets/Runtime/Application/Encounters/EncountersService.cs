using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Encounters
{
    /// <summary>
    /// Arms and clears Horde, Elite, and Boss encounters for a room identity.
    /// </summary>
    public sealed class EncountersService : IEncounters
    {
        public static readonly EncountersService Shared = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void BindShared()
        {
            EncountersAccess.Bind(Shared);
        }

        public void Arm(IRoomIdentity room)
        {
            if (room == null)
            {
                return;
            }

            var shell = RoomPassages.AsRoom(room);
            if (shell == null)
            {
                return;
            }

            RoomDormancy.WakeEncounters(shell);
        }

        public bool TryClear(string roomId)
        {
            if (string.IsNullOrEmpty(roomId))
            {
                return false;
            }

            var waves = Object.FindObjectsByType<RoomWaveDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (var i = 0; i < waves.Length; i++)
            {
                var director = waves[i];
                if (director != null && string.Equals(director.RoomId, roomId, System.StringComparison.Ordinal))
                {
                    director.DebugForceClear();
                    return true;
                }
            }

            var elites = Object.FindObjectsByType<EliteEncounterDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (var i = 0; i < elites.Length; i++)
            {
                var director = elites[i];
                if (director != null && string.Equals(director.RoomId, roomId, System.StringComparison.Ordinal))
                {
                    director.DebugForceClear();
                    return true;
                }
            }

            var bosses = Object.FindObjectsByType<BossEncounterActivator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (var i = 0; i < bosses.Length; i++)
            {
                var activator = bosses[i];
                if (activator == null)
                {
                    continue;
                }

                var identity = activator.GetComponentInParent<IRoomIdentity>(true);
                if (identity == null || !string.Equals(identity.RoomId, roomId, System.StringComparison.Ordinal))
                {
                    continue;
                }

                activator.DebugForceClear();
                return true;
            }

            return false;
        }

        public bool IsCleared(string roomId)
        {
            if (string.IsNullOrEmpty(roomId))
            {
                return false;
            }

            var waves = Object.FindObjectsByType<RoomWaveDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (var i = 0; i < waves.Length; i++)
            {
                var director = waves[i];
                if (director != null
                    && string.Equals(director.RoomId, roomId, System.StringComparison.Ordinal)
                    && director.IsCleared)
                {
                    return true;
                }
            }

            var elites = Object.FindObjectsByType<EliteEncounterDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (var i = 0; i < elites.Length; i++)
            {
                var director = elites[i];
                if (director != null
                    && string.Equals(director.RoomId, roomId, System.StringComparison.Ordinal)
                    && director.IsCleared)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

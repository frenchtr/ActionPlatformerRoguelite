#if UNITY_EDITOR || DEBUG
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Commands
{
    public static class EliteBossCommands
    {
        [Command("elite.begin", "Wake/begin the elite encounter. Optional room id.")]
        private static string EliteBegin(string roomId = null)
        {
            if (string.IsNullOrWhiteSpace(roomId))
            {
                DebugConsolePlayerResolver.TryResolveRoomId(null, out roomId, out _);
            }

            if (!DebugConsolePlayerResolver.TryResolveEliteDirector(roomId, out var director))
            {
                return string.IsNullOrEmpty(roomId)
                    ? "EliteEncounterDirector not found."
                    : $"EliteEncounterDirector not found for '{roomId}'.";
            }

            director.Wake();
            return $"Elite wake invoked for '{director.RoomId}' (begun={director.HasBegun}).";
        }

        [Command("boss.begin", "Wake/arm the boss encounter. Optional room id.")]
        private static string BossBegin(string roomId = null)
        {
            if (string.IsNullOrWhiteSpace(roomId))
            {
                DebugConsolePlayerResolver.TryResolveRoomId(null, out roomId, out _);
            }

            if (!DebugConsolePlayerResolver.TryResolveBossActivator(roomId, out var activator))
            {
                return string.IsNullOrEmpty(roomId)
                    ? "BossEncounterActivator not found."
                    : $"BossEncounterActivator not found for '{roomId}'.";
            }

            activator.Wake();
            return $"Boss wake invoked (armed={activator.IsArmed}).";
        }
    }
}
#endif

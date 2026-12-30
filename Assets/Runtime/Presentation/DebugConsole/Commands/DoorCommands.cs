#if UNITY_EDITOR || DEBUG
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Commands
{
    public static class DoorCommands
    {
        [Command("door.unlock", "Unlock doors in the resolved room (or all if none).")]
        private static string Unlock(string roomId = null)
        {
            DebugConsolePlayerResolver.TryResolveRoomId(roomId, out var resolved, out var source);
            var doors = DebugConsolePlayerResolver.FindDoorsForRoom(resolved);
            if (doors.Length == 0)
            {
                return "No doors found.";
            }

            var unlocked = 0;
            for (var i = 0; i < doors.Length; i++)
            {
                var door = doors[i];
                if (door == null || !door.IsLocked)
                {
                    continue;
                }

                door.Unlock();
                unlocked++;
            }

            return $"Unlocked {unlocked}/{doors.Length} doors (room={resolved ?? "all"}, via={source ?? "none"}).";
        }

        [Command("door.open", "Open unlocked doors in the resolved room (or all if none).")]
        private static string Open(string roomId = null)
        {
            DebugConsolePlayerResolver.TryResolveRoomId(roomId, out var resolved, out var source);
            var doors = DebugConsolePlayerResolver.FindDoorsForRoom(resolved);
            if (doors.Length == 0)
            {
                return "No doors found.";
            }

            var opened = 0;
            for (var i = 0; i < doors.Length; i++)
            {
                var door = doors[i];
                if (door == null || door.IsLocked || door.IsOpen)
                {
                    continue;
                }

                _ = door.Open(animate: false);
                opened++;
            }

            return $"Opened {opened}/{doors.Length} doors (room={resolved ?? "all"}, via={source ?? "none"}).";
        }
    }
}
#endif

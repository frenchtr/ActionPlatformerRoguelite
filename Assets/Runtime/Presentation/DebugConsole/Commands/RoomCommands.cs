#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using System.Text;
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using UnityEngine;
using PlayerRoot = TravisRFrench.ActionPlatformerRoguelite.Domain.Players.PlayerCharacter;
using RoomBehaviour = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Commands
{
    public static class RoomCommands
    {
        private static readonly HashSet<EntityId> FallbackClearedRooms = new();
        private static readonly RoomAutoClearMode AutoClearMode = new(roomId => Clear(roomId));

        [Command("room.list", "List loaded room ids (* = resolved default).")]
        private static string List()
        {
            DebugConsolePlayerResolver.TryResolveRoomId(null, out var activeId, out _);
            var rooms = DebugConsolePlayerResolver.ListRooms();
            if (rooms.Count == 0)
            {
                return "rooms: (none loaded)";
            }

            var sb = new StringBuilder("rooms:");
            for (var i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                if (room == null || string.IsNullOrEmpty(room.RoomId))
                {
                    continue;
                }

                var marker = string.Equals(room.RoomId, activeId, System.StringComparison.OrdinalIgnoreCase)
                    ? "*"
                    : string.Empty;
                sb.Append(' ').Append(marker).Append(room.RoomId);
            }

            return sb.ToString();
        }

        [Command("room.status", "Print room / wave director status. Optional room id.")]
        private static string Status(string roomId = null)
        {
            if (!DebugConsolePlayerResolver.TryResolveRoomId(roomId, out var resolved, out var source))
            {
                return "No room context. Use room.list or select room <id>.";
            }

            if (DebugConsolePlayerResolver.TryResolveWaveDirector(resolved, out var director))
            {
                return
                    $"room={resolved} via={source} begun={director.HasBegun} dormant={director.IsDormant} " +
                    $"wave={director.WaveIndex} alive={director.AliveCount} cleared={director.IsCleared} " +
                    $"endless={director.EndlessMode}.";
            }

            return $"room={resolved} via={source} (no RoomWaveDirector).";
        }

        [Command("room.clear", "Force-clear the resolved room (horde, elite, boss, or event).")]
        private static string Clear(string roomId = null)
        {
            if (!DebugConsolePlayerResolver.TryResolveRoomId(roomId, out var resolved, out var source))
            {
                return "No room context. Use room.list or select room <id>.";
            }

            var roomFound = DebugConsolePlayerResolver.TryResolveRoom(resolved, out var room);
            var hasEvent = DebugConsolePlayerResolver.TryResolveEventNpc(resolved, out var npc);
            var hasWave = DebugConsolePlayerResolver.TryResolveWaveDirector(resolved, out var director);
            var hasElite = DebugConsolePlayerResolver.TryResolveEliteDirector(resolved, out var elite);
            var hasBoss = DebugConsolePlayerResolver.TryResolveBossActivator(resolved, out var boss);
            var path = RoomForceClearPlan.Choose(
                roomFound,
                roomFound ? room.RoomType : default,
                hasEvent,
                hasWave,
                hasElite,
                hasBoss);

            switch (path)
            {
                case RoomForceClearPath.Skip:
                    return $"'{resolved}' does not seal on clear (via={source}).";
                case RoomForceClearPath.Event:
                    if (npc.TryClear())
                    {
                        return $"Cleared event '{resolved}' (via={source}).";
                    }

                    return npc.IsCleared
                        ? $"Event '{resolved}' was already cleared (via={source})."
                        : $"Event '{resolved}' did not clear (via={source}).";
                case RoomForceClearPath.Horde:
                    return $"{director.DebugForceClear()} (via={source})";
                case RoomForceClearPath.Elite:
                    return $"{elite.DebugForceClear()} (via={source})";
                case RoomForceClearPath.Boss:
                    return $"{boss.DebugForceClear()} (via={source})";
                default:
                    return PublishFallback(room, resolved, source);
            }
        }

        [Command("room.autoclear", "Toggle auto-clear for sealed rooms. Omit to toggle, or pass 1/0.")]
        private static string AutoClear(int enabled = -1)
        {
            var turnOn = enabled < 0 ? !AutoClearMode.Enabled : enabled != 0;
            if (!turnOn)
            {
                AutoClearMode.Disable();
                return "Room auto-clear off.";
            }

            if (!DebugConsolePlayerResolver.TryResolveSignalBus(out var bus))
            {
                return "Signal bus not available.";
            }

            AutoClearMode.Enable(bus);
            return $"Room auto-clear on. {Clear(null)}";
        }

        private static string PublishFallback(RoomBehaviour room, string resolved, string source)
        {
            if (!DebugConsolePlayerResolver.TryResolveSignalBus(out var bus))
            {
                return "Signal bus not available.";
            }

            if (room != null && !FallbackClearedRooms.Add(room.GetEntityId()))
            {
                return $"'{resolved}' was already cleared (via={source}).";
            }

            bus.Publish(new RoomClearedSignal { RoomId = resolved });
            return $"Published RoomClearedSignal for '{resolved}' (via={source}, no encounter director).";
        }

        [Command("room.enemies.kill", "Kill non-player killables in the resolved room scene.")]
        [Command("killall", "Alias for room.enemies.kill (player room / selection).")]
        private static string EnemiesKill(string roomId = null)
        {
            if (!DebugConsolePlayerResolver.TryResolveRoomId(roomId, out var resolved, out var source))
            {
                return "No room context. Use room.list or select room <id>.";
            }

            if (DebugConsolePlayerResolver.TryResolveWaveDirector(resolved, out var director))
            {
                var killed = director.DebugKillEnemies();
                return $"Killed {killed} enemies in '{resolved}' (via={source}).";
            }

            // Fallback: kill by matching room parent id across loaded killables.
            var killedFallback = 0;
            var killables = Object.FindObjectsByType<KillableBehaviour>(FindObjectsSortMode.None);
            for (var i = 0; i < killables.Length; i++)
            {
                var killable = killables[i];
                if (killable == null || killable.Killable == null || killable.IsKilled)
                {
                    continue;
                }

                if (killable.GetComponentInParent<PlayerRoot>() != null)
                {
                    continue;
                }

                var room = killable.GetComponentInParent<RoomBehaviour>();
                if (room == null
                    || !string.Equals(room.RoomId, resolved, System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                killable.Killable.Kill();
                killedFallback++;
            }

            return $"Killed {killedFallback} enemies in '{resolved}' (via={source}, no wave director).";
        }

        [Command("room.wave.skip", "Skip the current wave for the resolved room.")]
        private static string WaveSkip(string roomId = null)
        {
            if (!DebugConsolePlayerResolver.TryResolveRoomId(roomId, out var resolved, out var source))
            {
                return "No room context. Use room.list or select room <id>.";
            }

            if (!DebugConsolePlayerResolver.TryResolveWaveDirector(resolved, out var director))
            {
                return $"No RoomWaveDirector for '{resolved}'.";
            }

            return $"{director.DebugSkipWave()} (via={source})";
        }

        [Command("encounter.budget", "Set the room's maximum budget. Ignored once the schedule has been built.")]
        private static string SetBudget(int budget, string roomId = null)
        {
            if (!DebugConsolePlayerResolver.TryResolveRoomId(roomId, out var resolved, out var source))
            {
                return "No room context. Use room.list or select room <id>.";
            }

            if (DebugConsolePlayerResolver.TryResolveWaveDirector(resolved, out var director))
            {
                director.SetMaximumBudget(budget);
                return
                    $"Requested room maximum {budget} on '{resolved}' (via={source}). " +
                    "A schedule that is already built keeps its waves.";
            }

            if (DebugConsolePlayerResolver.TryResolveEliteDirector(resolved, out var elite))
            {
                elite.SetMaximumBudget(budget);
                return
                    $"Requested room maximum {budget} on '{resolved}' (via={source}). " +
                    "A schedule that is already built keeps its waves.";
            }

            return $"No encounter director for '{resolved}'.";
        }

        [Command("encounter.wallet", "Print the shared encounter budget, or set it when an amount is passed.")]
        private static string Wallet(int amount = -1)
        {
            var budget = EncounterBudgetHost.Shared;
            if (budget == null)
            {
                return "Encounter budget is not available.";
            }

            if (amount >= 0)
            {
                budget.SetCurrent(amount);
            }

            return $"Encounter budget {budget.Current}/{budget.Ceiling}.";
        }

        [Command("encounter.wallet.add", "Add to the shared encounter budget, up to its ceiling.")]
        private static string WalletAdd(int amount)
        {
            var budget = EncounterBudgetHost.Shared;
            if (budget == null)
            {
                return "Encounter budget is not available.";
            }

            budget.Add(amount);
            return $"Encounter budget {budget.Current}/{budget.Ceiling}.";
        }

        [Command("encounter.overlay", "Show or hide the encounter budget overlay. Omit to toggle, or pass 1/0.")]
        private static string Overlay(int visible = -1)
        {
            if (visible < 0)
            {
                EncounterBudgetOverlay.Visible = !EncounterBudgetOverlay.Visible;
            }
            else
            {
                EncounterBudgetOverlay.Visible = visible != 0;
            }

            return EncounterBudgetOverlay.Visible
                ? "Encounter budget overlay shown."
                : "Encounter budget overlay hidden.";
        }
    }
}
#endif

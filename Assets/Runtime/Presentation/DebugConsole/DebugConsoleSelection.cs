using System;
using System.Collections.Generic;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops.ShopMenu;
using UnityEngine;
using RoomBehaviour = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole
{
    /// <summary>
    /// Single sticky selection slot for debug console commands.
    /// </summary>
    public static class DebugConsoleSelection
    {
        public static DebugConsoleSelectionKind Kind { get; private set; }

        public static string Id { get; private set; }

        public static bool HasSelection =>
            Kind != DebugConsoleSelectionKind.None && !string.IsNullOrEmpty(Id);

        public static void Clear()
        {
            Kind = DebugConsoleSelectionKind.None;
            Id = null;
        }

        public static string Describe()
        {
            if (!HasSelection)
            {
                return "select: (none)";
            }

            return $"select: {Kind.ToString().ToLowerInvariant()} '{Id}'";
        }

        public static string Set(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return Describe();
            }

            if (string.Equals(token, "clear", StringComparison.OrdinalIgnoreCase))
            {
                Clear();
                return "select cleared.";
            }

            var matches = FindMatches(token);
            if (matches.Count == 0)
            {
                return $"No selectable entity matched '{token}'. Try select room|shop <id>.";
            }

            if (matches.Count == 1)
            {
                Kind = matches[0].Kind;
                Id = matches[0].Id;
                return Describe();
            }

            var sb = new StringBuilder();
            sb.Append($"Ambiguous '{token}'. Matches:");
            for (var i = 0; i < matches.Count; i++)
            {
                sb.Append($" [{matches[i].Kind.ToString().ToLowerInvariant()}:{matches[i].Id}]");
            }

            sb.Append(". Use select room|shop <id>.");
            return sb.ToString();
        }

        public static string Set(string kindToken, string id)
        {
            if (string.IsNullOrWhiteSpace(kindToken) || string.IsNullOrWhiteSpace(id))
            {
                return "Usage: select <kind> <id> (kind=room|shop).";
            }

            if (!TryParseKind(kindToken, out var kind))
            {
                return $"Unknown kind '{kindToken}'. Use room or shop.";
            }

            Kind = kind;
            Id = id.Trim();
            return Describe();
        }

        public static bool TryGet(DebugConsoleSelectionKind expected, out string id)
        {
            id = null;
            if (!HasSelection || Kind != expected)
            {
                return false;
            }

            id = Id;
            return true;
        }

        private static bool TryParseKind(string token, out DebugConsoleSelectionKind kind)
        {
            kind = DebugConsoleSelectionKind.None;
            if (string.Equals(token, "room", StringComparison.OrdinalIgnoreCase))
            {
                kind = DebugConsoleSelectionKind.Room;
                return true;
            }

            if (string.Equals(token, "shop", StringComparison.OrdinalIgnoreCase))
            {
                kind = DebugConsoleSelectionKind.Shop;
                return true;
            }

            return false;
        }

        private static List<(DebugConsoleSelectionKind Kind, string Id)> FindMatches(string token)
        {
            var matches = new List<(DebugConsoleSelectionKind, string)>();
            var rooms = UnityEngine.Object.FindObjectsByType<RoomBehaviour>(FindObjectsSortMode.None);
            for (var i = 0; i < rooms.Length; i++)
            {
                var room = rooms[i];
                if (room != null
                    && !string.IsNullOrEmpty(room.RoomId)
                    && string.Equals(room.RoomId, token, StringComparison.OrdinalIgnoreCase))
                {
                    matches.Add((DebugConsoleSelectionKind.Room, room.RoomId));
                }
            }

            var directors = UnityEngine.Object.FindObjectsByType<RoomWaveDirector>(FindObjectsSortMode.None);
            for (var i = 0; i < directors.Length; i++)
            {
                var director = directors[i];
                if (director == null || string.IsNullOrEmpty(director.RoomId))
                {
                    continue;
                }

                if (!string.Equals(director.RoomId, token, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!ContainsId(matches, DebugConsoleSelectionKind.Room, director.RoomId))
                {
                    matches.Add((DebugConsoleSelectionKind.Room, director.RoomId));
                }
            }

            var counters = UnityEngine.Object.FindObjectsByType<ShopCounterInteractable>(FindObjectsSortMode.None);
            for (var i = 0; i < counters.Length; i++)
            {
                var shopId = DebugConsolePlayerResolver.ResolveShopId(counters[i]);
                if (!string.IsNullOrEmpty(shopId)
                    && string.Equals(shopId, token, StringComparison.OrdinalIgnoreCase)
                    && !ContainsId(matches, DebugConsoleSelectionKind.Shop, shopId))
                {
                    matches.Add((DebugConsoleSelectionKind.Shop, shopId));
                }
            }

            var shops = ShopsAccess.Current;
            if (shops != null && shops.IsOpen && !string.IsNullOrEmpty(shops.OpenShopId)
                && string.Equals(shops.OpenShopId, token, StringComparison.OrdinalIgnoreCase)
                && !ContainsId(matches, DebugConsoleSelectionKind.Shop, shops.OpenShopId))
            {
                matches.Add((DebugConsoleSelectionKind.Shop, shops.OpenShopId));
            }

            var shopScreens = UnityEngine.Object.FindObjectsByType<ShopScreen>(FindObjectsSortMode.None);
            for (var i = 0; i < shopScreens.Length; i++)
            {
                var screen = shopScreens[i];
                if (screen == null || !screen.IsShowingShop || string.IsNullOrEmpty(screen.OpenShopId))
                {
                    continue;
                }

                if (string.Equals(screen.OpenShopId, token, StringComparison.OrdinalIgnoreCase)
                    && !ContainsId(matches, DebugConsoleSelectionKind.Shop, screen.OpenShopId))
                {
                    matches.Add((DebugConsoleSelectionKind.Shop, screen.OpenShopId));
                }
            }

            return matches;
        }

        private static bool ContainsId(
            List<(DebugConsoleSelectionKind Kind, string Id)> matches,
            DebugConsoleSelectionKind kind,
            string id)
        {
            for (var i = 0; i < matches.Count; i++)
            {
                if (matches[i].Kind == kind
                    && string.Equals(matches[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

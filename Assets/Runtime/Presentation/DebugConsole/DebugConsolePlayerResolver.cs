using System;
using System.Collections.Generic;
using System.Reflection;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Application;
using TravisRFrench.ActionPlatformerRoguelite.Application.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Application.Events;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Events;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Events;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops.ShopMenu;
using TravisRFrench.Signals;
using UnityEngine;
using ExperienceState = TravisRFrench.ActionPlatformerRoguelite.Domain.Experience.Experience;
using HealthState = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health;
using ManaState = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana.Mana;
using Object = UnityEngine.Object;
using PlayerRoot = TravisRFrench.ActionPlatformerRoguelite.Domain.Players.PlayerCharacter;
using RoomBehaviour = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole
{
    /// <summary>
    /// Shared lookups for developer console commands (player, wallets, run systems, rooms).
    /// </summary>
    public static class DebugConsolePlayerResolver
    {
        private static readonly FieldInfo ShopCounterIdField =
            typeof(ShopCounterInteractable).GetField(
                "shopId",
                BindingFlags.Instance | BindingFlags.NonPublic);

        public static bool TryResolvePlayer(out GameObject player)
        {
            // The player root and a mesh child can both be tagged Player.
            // FindGameObjectWithTag returns either one, so prefer the composition root.
            var character = Object.FindAnyObjectByType<PlayerRoot>();
            if (character != null)
            {
                player = character.gameObject;
                return true;
            }

            var tagged = GameObject.FindGameObjectsWithTag("Player");
            foreach (var candidate in tagged)
            {
                var behaviour = FindInHierarchy<HealthBehaviour>(candidate);
                if (behaviour != null)
                {
                    player = behaviour.gameObject;
                    return true;
                }
            }

            var health = Object.FindAnyObjectByType<HealthBehaviour>();
            if (health != null)
            {
                player = health.gameObject;
                return true;
            }

            player = null;
            return false;
        }

        public static bool TryResolvePlayerHealth(out HealthState health)
        {
            health = null;
            if (!TryResolvePlayer(out var player))
            {
                return false;
            }

            var behaviour = FindInHierarchy<HealthBehaviour>(player);
            if (behaviour?.Health == null)
            {
                return false;
            }

            health = behaviour.Health;
            return true;
        }

        public static bool TryResolvePlayerMana(out ManaState mana)
        {
            mana = null;
            if (!TryResolvePlayer(out var player))
            {
                return false;
            }

            var behaviour = FindInHierarchy<ManaBehaviour>(player);
            if (behaviour?.Mana == null)
            {
                return false;
            }

            mana = behaviour.Mana;
            return true;
        }

        public static bool TryResolvePlayerExperience(out ExperienceState experience)
        {
            experience = null;
            if (!TryResolvePlayer(out var player))
            {
                return false;
            }

            var behaviour = FindInHierarchy<ExperienceBehaviour>(player);
            if (behaviour?.Experience == null)
            {
                return false;
            }

            experience = behaviour.Experience;
            return true;
        }

        public static bool TryResolveAbilityCaster(out AbilityCasterModule caster)
        {
            caster = null;
            if (!TryResolvePlayer(out var player))
            {
                return false;
            }

            caster = FindInHierarchy<AbilityCasterModule>(player);
            return caster != null;
        }

        public static bool TryResolveRelicInventory(out IRelicInventory inventory)
        {
            inventory = null;
            if (!TryResolvePlayer(out var player))
            {
                return false;
            }

            inventory = FindInHierarchy<RelicInventoryBehaviour>(player);
            return inventory != null;
        }

        public static bool TryResolveRunHost(out IRunHost host)
        {
            host = null;
            if (!TryResolvePlayer(out var player))
            {
                return false;
            }

            var behaviour = FindInHierarchy<RunHostBehaviour>(player);
            if (behaviour == null)
            {
                return false;
            }

            host = behaviour;
            return true;
        }

        public static bool TryResolveEvolutionState(out EvolutionStateBehaviour evolutions)
        {
            evolutions = null;
            if (!TryResolvePlayer(out var player))
            {
                return false;
            }

            evolutions = FindInHierarchy<EvolutionStateBehaviour>(player);
            return evolutions != null;
        }

        public static bool TryResolveGoldWallet(out IGoldWallet wallet)
        {
            wallet = null;

            if (RunGoldAccess.Wallet != null)
            {
                wallet = RunGoldAccess.Wallet;
                return true;
            }

            var behaviour = Object.FindAnyObjectByType<GoldWalletBehaviour>();
            if (behaviour != null)
            {
                wallet = behaviour;
                return true;
            }

            var bootstrap = Object.FindAnyObjectByType<RunMetaBootstrap>();
            if (bootstrap?.GoldWallet == null)
            {
                return false;
            }

            wallet = bootstrap.GoldWallet;
            return true;
        }

        public static bool TryResolveMetaProgressionService(out MetaProgressionService service)
        {
            service = ApplicationManager.Instance?.Service?.MetaProgression as MetaProgressionService;
            return service != null;
        }

        public static bool TryResolveMetaCurrencyWallet(out MetaCurrencyWallet wallet)
        {
            wallet = null;
            if (!TryResolveMetaProgressionService(out var meta) || meta.Wallet == null)
            {
                return false;
            }

            wallet = meta.Wallet;
            return true;
        }

        public static bool TryResolveSignalBus(out ISignalBus bus)
        {
            bus = ApplicationManager.Instance?.Service?.SignalBus;
            return bus != null;
        }

        public static bool TryResolveRunEndTracker(out RunEndTracker tracker)
        {
            tracker = null;
            var behaviour = Object.FindAnyObjectByType<RunEndTrackerBehaviour>();
            if (behaviour?.Tracker == null)
            {
                return false;
            }

            tracker = behaviour.Tracker;
            return true;
        }

        public static bool TryResolveRunController(out RunController controller)
        {
            controller = Object.FindAnyObjectByType<RunController>();
            return controller != null;
        }

        public static bool TryResolveUiService(out UIService uiService)
        {
            uiService = Object.FindAnyObjectByType<UIService>();
            if (uiService != null)
            {
                return true;
            }

            var root = Object.FindAnyObjectByType<UIRoot>();
            if (root == null)
            {
                return false;
            }

            var field = typeof(UIRoot).GetField(
                "uiService",
                BindingFlags.Instance | BindingFlags.NonPublic);
            uiService = field?.GetValue(root) as UIService;
            return uiService != null;
        }

        public static bool TryResolveUiRoot(out UIRoot root)
        {
            root = Object.FindAnyObjectByType<UIRoot>();
            return root != null;
        }

        public static bool TryResolveOfferings(out IOfferings offerings)
        {
            var coordinator = Object.FindAnyObjectByType<RunUiCoordinator>(FindObjectsInactive.Include);
            offerings = coordinator;
            return offerings != null;
        }

        public static bool TryResolveOfferingScreen(out OfferingScreen screen)
        {
            screen = Object.FindAnyObjectByType<OfferingScreen>(FindObjectsInactive.Include);
            return screen != null;
        }

        public static bool TryResolveShopScreen(out ShopScreen screen)
        {
            screen = Object.FindAnyObjectByType<ShopScreen>(FindObjectsInactive.Include);
            return screen != null;
        }

        public static bool TryResolveShopStockLedger(out ShopStockLedger ledger)
        {
            ledger = Object.FindAnyObjectByType<ShopStockLedger>();
            if (ledger != null)
            {
                return true;
            }

            ledger = Resources.FindObjectsOfTypeAll<ShopStockLedger>() is { Length: > 0 } found
                ? found[0]
                : null;
            return ledger != null;
        }

        public static bool TryResolveActiveRoomId(out string roomId)
        {
            roomId = null;
            var rooms = Object.FindObjectsByType<RoomBehaviour>(FindObjectsSortMode.None);
            foreach (var room in rooms)
            {
                if (room != null && room.IsPlayerInside() && !string.IsNullOrEmpty(room.RoomId))
                {
                    roomId = room.RoomId;
                    return true;
                }
            }

            var waveDirector = Object.FindAnyObjectByType<RoomWaveDirector>();
            if (waveDirector != null && !string.IsNullOrEmpty(waveDirector.RoomId))
            {
                roomId = waveDirector.RoomId;
                return true;
            }

            foreach (var room in rooms)
            {
                if (room != null && !string.IsNullOrEmpty(room.RoomId))
                {
                    roomId = room.RoomId;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Explicit arg → sticky room select → spatial/default active room.
        /// </summary>
        public static bool TryResolveRoomId(string explicitId, out string roomId, out string source)
        {
            if (!string.IsNullOrWhiteSpace(explicitId))
            {
                roomId = explicitId.Trim();
                source = "arg";
                return true;
            }

            if (DebugConsoleSelection.TryGet(DebugConsoleSelectionKind.Room, out roomId))
            {
                source = "select";
                return true;
            }

            if (TryResolveActiveRoomId(out roomId))
            {
                source = "context";
                return true;
            }

            roomId = null;
            source = null;
            return false;
        }

        public static bool TryResolveShopId(string explicitId, out string shopId, out string source)
        {
            if (!string.IsNullOrWhiteSpace(explicitId))
            {
                shopId = explicitId.Trim();
                source = "arg";
                return true;
            }

            var shops = ShopsAccess.Current;
            if (shops != null && shops.IsOpen && !string.IsNullOrEmpty(shops.OpenShopId))
            {
                shopId = shops.OpenShopId;
                source = "shops";
                return true;
            }

            if (TryResolveShopScreen(out var screen) && screen.IsShowingShop
                && !string.IsNullOrEmpty(screen.OpenShopId))
            {
                shopId = screen.OpenShopId;
                source = "ui";
                return true;
            }

            if (DebugConsoleSelection.TryGet(DebugConsoleSelectionKind.Shop, out shopId))
            {
                source = "select";
                return true;
            }

            if (TryResolveActiveRoomId(out var roomId))
            {
                shopId = roomId;
                source = "room";
                return true;
            }

            shopId = null;
            source = null;
            return false;
        }

        public static string ResolveShopId(ShopCounterInteractable counter)
        {
            if (counter == null)
            {
                return null;
            }

            var serialized = ShopCounterIdField?.GetValue(counter) as string;
            if (!string.IsNullOrEmpty(serialized))
            {
                return serialized;
            }

            var identity = counter.GetComponentInParent<IRoomIdentity>();
            if (identity != null && !string.IsNullOrEmpty(identity.RoomId))
            {
                return identity.RoomId;
            }

            return "Shop";
        }

        public static bool TryResolveRoom(string roomId, out RoomBehaviour room)
        {
            room = null;
            if (string.IsNullOrEmpty(roomId))
            {
                return false;
            }

            var rooms = Object.FindObjectsByType<RoomBehaviour>(FindObjectsSortMode.None);
            for (var i = 0; i < rooms.Length; i++)
            {
                var candidate = rooms[i];
                if (candidate == null
                    || !string.Equals(candidate.RoomId, roomId, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (candidate.IsPlayerInside())
                {
                    room = candidate;
                    return true;
                }

                room ??= candidate;
            }

            return room != null;
        }

        public static bool TryResolveEventNpc(string roomId, out EventNpcInteractable npc)
        {
            npc = null;
            if (string.IsNullOrEmpty(roomId))
            {
                return false;
            }

            var npcs = Object.FindObjectsByType<EventNpcInteractable>(FindObjectsSortMode.None);
            for (var i = 0; i < npcs.Length; i++)
            {
                var candidate = npcs[i];
                if (candidate == null)
                {
                    continue;
                }

                var room = candidate.GetComponentInParent<RoomBehaviour>(true);
                if (room != null
                    && string.Equals(room.RoomId, roomId, StringComparison.OrdinalIgnoreCase))
                {
                    npc = candidate;
                    return true;
                }
            }

            return false;
        }

        public static bool TryResolveWaveDirector(string roomId, out RoomWaveDirector director)
        {
            director = null;
            var directors = Object.FindObjectsByType<RoomWaveDirector>(FindObjectsSortMode.None);
            for (var i = 0; i < directors.Length; i++)
            {
                var candidate = directors[i];
                if (candidate != null
                    && string.Equals(candidate.RoomId, roomId, StringComparison.OrdinalIgnoreCase))
                {
                    director = candidate;
                    return true;
                }
            }

            return false;
        }

        public static bool TryResolveEliteDirector(string roomId, out EliteEncounterDirector director)
        {
            director = null;
            var directors = Object.FindObjectsByType<EliteEncounterDirector>(FindObjectsSortMode.None);
            for (var i = 0; i < directors.Length; i++)
            {
                var candidate = directors[i];
                if (candidate == null)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(roomId)
                    || string.Equals(candidate.RoomId, roomId, StringComparison.OrdinalIgnoreCase))
                {
                    director = candidate;
                    return true;
                }
            }

            return false;
        }

        public static bool TryResolveBossActivator(string roomId, out BossEncounterActivator activator)
        {
            activator = null;
            var activators = Object.FindObjectsByType<BossEncounterActivator>(FindObjectsSortMode.None);
            for (var i = 0; i < activators.Length; i++)
            {
                var candidate = activators[i];
                if (candidate == null)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(roomId))
                {
                    activator = candidate;
                    return true;
                }

                var room = candidate.GetComponentInParent<RoomBehaviour>();
                if (room != null
                    && string.Equals(room.RoomId, roomId, StringComparison.OrdinalIgnoreCase))
                {
                    activator = candidate;
                    return true;
                }
            }

            return false;
        }

        public static IReadOnlyList<RoomBehaviour> ListRooms()
        {
            return Object.FindObjectsByType<RoomBehaviour>(FindObjectsSortMode.None);
        }

        public static IReadOnlyList<string> ListShopIds()
        {
            var ids = new List<string>();
            var counters = Object.FindObjectsByType<ShopCounterInteractable>(FindObjectsSortMode.None);
            for (var i = 0; i < counters.Length; i++)
            {
                var id = ResolveShopId(counters[i]);
                if (!string.IsNullOrEmpty(id) && !ids.Contains(id))
                {
                    ids.Add(id);
                }
            }

            if (TryResolveShopStockLedger(out var ledger))
            {
                var ledgerIds = ledger.ListShopIds();
                for (var i = 0; i < ledgerIds.Count; i++)
                {
                    if (!ids.Contains(ledgerIds[i]))
                    {
                        ids.Add(ledgerIds[i]);
                    }
                }
            }

            return ids;
        }

        public static bool TryFindRelicDefinition(string id, out RelicDefinition relic)
        {
            relic = null;
            if (string.IsNullOrWhiteSpace(id))
            {
                return false;
            }

            var all = Resources.FindObjectsOfTypeAll<RelicDefinition>();
            for (var i = 0; i < all.Length; i++)
            {
                var candidate = all[i];
                if (candidate != null
                    && string.Equals(candidate.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    relic = candidate;
                    return true;
                }
            }

            return false;
        }

        public static bool TryFindMetaUpgrade(string id, out MetaUpgradeDefinition upgrade)
        {
            upgrade = null;
            if (string.IsNullOrWhiteSpace(id))
            {
                return false;
            }

            if (TryResolveMetaProgressionService(out var meta) && meta.Upgrades != null)
            {
                for (var i = 0; i < meta.Upgrades.Count; i++)
                {
                    var candidate = meta.Upgrades[i];
                    if (candidate != null
                        && string.Equals(candidate.Id, id, StringComparison.OrdinalIgnoreCase))
                    {
                        upgrade = candidate;
                        return true;
                    }
                }
            }

            var all = Resources.FindObjectsOfTypeAll<MetaUpgradeDefinition>();
            for (var i = 0; i < all.Length; i++)
            {
                var candidate = all[i];
                if (candidate != null
                    && string.Equals(candidate.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    upgrade = candidate;
                    return true;
                }
            }

            return false;
        }

        public static Door[] FindDoorsForRoom(string roomId)
        {
            var doors = Object.FindObjectsByType<Door>(FindObjectsSortMode.None);
            if (string.IsNullOrEmpty(roomId))
            {
                return doors;
            }

            var filtered = new List<Door>();
            for (var i = 0; i < doors.Length; i++)
            {
                var door = doors[i];
                if (door == null)
                {
                    continue;
                }

                var room = door.GetComponentInParent<RoomBehaviour>();
                if (room != null
                    && string.Equals(room.RoomId, roomId, StringComparison.OrdinalIgnoreCase))
                {
                    filtered.Add(door);
                }
            }

            return filtered.ToArray();
        }

        private static T FindInHierarchy<T>(GameObject candidate)
            where T : Component
        {
            if (candidate == null)
            {
                return null;
            }

            return candidate.GetComponent<T>()
                ?? candidate.GetComponentInParent<T>(true)
                ?? candidate.GetComponentInChildren<T>(true);
        }
    }
}

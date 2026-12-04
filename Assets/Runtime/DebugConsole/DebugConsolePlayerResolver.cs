using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using PlayerCharacter = TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEngine;
using ExperienceState = TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience.Experience;
using HealthState = TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health;
using RoomBehaviour = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole
{
    /// <summary>
    /// Shared lookups for developer console commands (player, wallets, run systems, rooms).
    /// </summary>
    public static class DebugConsolePlayerResolver
    {
        public static bool TryResolvePlayer(out GameObject player)
        {
            // The player root and a mesh child can both be tagged Player.
            // FindGameObjectWithTag returns either one, so prefer the composition root.
            var character = Object.FindAnyObjectByType<PlayerCharacter>();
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

        public static bool TryResolveGoldWallet(out IGoldWallet wallet)
        {
            wallet = null;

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

        public static bool TryResolveActiveRoomId(out string roomId)
        {
            roomId = null;
            var rooms = Object.FindObjectsByType<RoomBehaviour>();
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

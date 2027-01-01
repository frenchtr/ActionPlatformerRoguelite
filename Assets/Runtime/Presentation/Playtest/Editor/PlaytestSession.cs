using System;
using System.Collections.Generic;
using System.IO;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Playtest
{
    /// <summary>
    /// Reads and mutates the live Play Mode session through game APIs. CLI commands
    /// stay thin wrappers around this surface so EditMode tests can cover it.
    /// </summary>
    public static class PlaytestSession
    {
        public const string DefaultCaptureDirectory = "Screenshots/playtest";

        public static PlaytestStatus ReadStatus()
        {
            var status = new PlaytestStatus
            {
                IsPlaying = EditorApplication.isPlaying,
                IsPaused = EditorApplication.isPaused,
                FrameCount = Time.frameCount,
                Time = Time.time,
                LoadedScenes = ReadLoadedScenes(),
            };

            status.GameplayLoaded = ContainsScene(status.LoadedScenes, RunSceneLoader.GameplaySceneName);
            status.HubLoaded = ContainsScene(status.LoadedScenes, RunSceneLoader.HubSceneName);
            status.ActiveRoomCount = Room.ActiveRooms.Count;
            status.EnemyCount = Object.FindObjectsByType<EnemyDeath>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;

            if (TryResolvePlayer(out var player))
            {
                FillPlayer(status, player);
            }

            status.IsReady = IsReady(status);
            return status;
        }

        public static bool IsReady(PlaytestStatus status)
        {
            return status != null
                && status.IsPlaying
                && status.FrameCount > 0
                && status.GameplayLoaded
                && status.HubLoaded
                && status.HasPlayer;
        }

        public static bool TryTeleport(Vector3 position, out string error)
        {
            error = null;
            if (!EditorApplication.isPlaying)
            {
                error = "Teleport needs Play Mode. Start Play Mode, then wait until the player is ready.";
                return false;
            }

            if (!TryResolvePlayer(out var player))
            {
                error = "No player is in the loaded scenes.";
                return false;
            }

            var movement = player.GetComponent<CharacterMovementController>()
                ?? player.GetComponentInChildren<CharacterMovementController>(true);
            if (movement == null)
            {
                error = "The player has no CharacterMovementController, so a motor teleport cannot run.";
                return false;
            }

            movement.TeleportTo(position);
            return true;
        }

        public static bool TryFrameScene(out string error)
        {
            error = null;
            var sceneView = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            if (sceneView == null)
            {
                error = "No Scene View is open.";
                return false;
            }

            Vector3 focus;
            if (TryResolvePlayer(out var player))
            {
                focus = player.transform.position;
                Selection.activeGameObject = player;
            }
            else if (Camera.main != null)
            {
                focus = Camera.main.transform.position + Camera.main.transform.forward * 8f;
            }
            else
            {
                error = "No player or main camera is available to frame.";
                return false;
            }

            var rotation = Camera.main != null
                ? Camera.main.transform.rotation
                : sceneView.rotation;
            sceneView.LookAt(focus, rotation, 8f);
            sceneView.Repaint();
            SceneView.RepaintAll();
            return true;
        }

        public static string ResolveCapturePath(string path, string fallbackFileName)
        {
            var projectRoot = Directory.GetParent(UnityEngine.Application.dataPath)?.FullName
                ?? Directory.GetCurrentDirectory();
            var resolved = string.IsNullOrWhiteSpace(path)
                ? Path.Combine(DefaultCaptureDirectory, fallbackFileName)
                : path;
            if (!Path.IsPathRooted(resolved))
            {
                resolved = Path.Combine(projectRoot, resolved);
            }

            return Path.GetFullPath(resolved);
        }

        public static string ResolveCaptureDirectory(string directory)
        {
            return ResolveCapturePath(
                string.IsNullOrWhiteSpace(directory) ? DefaultCaptureDirectory : directory,
                "observe");
        }

        private static void FillPlayer(PlaytestStatus status, GameObject player)
        {
            status.HasPlayer = true;
            status.PlayerName = player.name;
            var position = player.transform.position;
            status.PlayerX = position.x;
            status.PlayerY = position.y;
            status.PlayerZ = position.z;

            var movement = player.GetComponent<CharacterMovementController>()
                ?? player.GetComponentInChildren<CharacterMovementController>(true);
            if (movement != null)
            {
                status.FacingSign = movement.FacingSign;
                status.Grounded = movement.CaptureMotorSnapshot().IsStableOnGround;
                if (movement.Motor != null)
                {
                    var velocity = movement.Motor.BaseVelocity;
                    status.VelocityX = velocity.x;
                    status.VelocityY = velocity.y;
                    status.VelocityZ = velocity.z;
                }
            }

            if (DebugConsolePlayerResolver.TryResolvePlayerHealth(out var health) && health != null)
            {
                status.HasHealth = true;
                status.HealthCurrent = health.Current.Value;
                status.HealthMaximum = health.Maximum.Value;
                status.HealthDead = health.IsDead;
            }

            if (DebugConsolePlayerResolver.TryResolvePlayerMana(out var mana) && mana != null)
            {
                status.HasMana = true;
                status.ManaCurrent = mana.Current.Value;
                status.ManaMaximum = mana.Maximum.Value;
            }

            var wallet = player.GetComponent<GoldWalletBehaviour>()
                ?? player.GetComponentInChildren<GoldWalletBehaviour>(true);
            if (wallet != null)
            {
                status.HasGold = true;
                status.Gold = wallet.Balance;
            }

            var room = FindCurrentRoom(position);
            if (room != null)
            {
                status.HasRoom = true;
                status.RoomId = room.RoomId;
                status.RoomType = room.RoomType.ToString();
            }
        }

        private static Room FindCurrentRoom(Vector3 position)
        {
            Room nearest = null;
            var nearestDistance = float.MaxValue;
            var rooms = Room.ActiveRooms;
            for (var i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                if (room == null)
                {
                    continue;
                }

                if (room.IsPlayerInside())
                {
                    return room;
                }

                var distance = Vector3.Distance(position, room.transform.position);
                if (distance < nearestDistance)
                {
                    nearest = room;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        private static bool TryResolvePlayer(out GameObject player)
        {
            return DebugConsolePlayerResolver.TryResolvePlayer(out player);
        }

        private static string[] ReadLoadedScenes()
        {
            var names = new List<string>(SceneManager.sceneCount);
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.IsValid() && scene.isLoaded)
                {
                    names.Add(scene.name);
                }
            }

            return names.ToArray();
        }

        private static bool ContainsScene(string[] scenes, string name)
        {
            for (var i = 0; i < scenes.Length; i++)
            {
                if (string.Equals(scenes[i], name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

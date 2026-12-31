using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Application.Room;
using TravisRFrench.ActionPlatformerRoguelite.Content.Room;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Room;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Room;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.RemainingEnemyIndicator
{
    /// <summary>
    /// Edge arrow for living enemies that are all off screen in the room the player is inside.
    /// Runs after the default camera update so the projection matches this frame.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class RemainingEnemyIndicator : MonoBehaviour
    {
        [SerializeField]
        private RemainingEnemyIndicatorView view;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private float padding = 24f;

        private readonly List<EnemySighting> sightings = new();
        private RemainingEnemyIndicatorPresenter presenter;

        private void Awake()
        {
            if (this.view == null)
            {
                this.view = this.GetComponent<RemainingEnemyIndicatorView>();
            }

            if (this.view == null)
            {
                Debug.LogError("[RemainingEnemyIndicator] View is not assigned.", this);
                return;
            }

            this.presenter = new RemainingEnemyIndicatorPresenter(this.view);
            this.view.Hide();
        }

        private void LateUpdate()
        {
            if (this.presenter == null)
            {
                return;
            }

            var canvasSize = this.CanvasSize();
            var room = FindPlayerRoom();
            var combatRoom = room != null && RoomExitClearPolicy.RequiresClear(room.RoomType);
            this.sightings.Clear();
            if (combatRoom)
            {
                this.CollectSightings(room, canvasSize);
            }

            this.presenter.Present(combatRoom, this.PlayerPlanar(), this.sightings, canvasSize, this.padding);
        }

        private Vector2 CanvasSize()
        {
            var rect = this.GetComponent<RectTransform>();
            if (rect == null)
            {
                return Vector2.zero;
            }

            return rect.rect.size;
        }

        private Vector2 PlayerPlanar()
        {
            var root = this.playerService != null ? this.playerService.Player?.Root : null;
            if (root != null)
            {
                var position = root.position;
                return new Vector2(position.x, position.y);
            }

            var camera = Camera.main;
            if (camera == null)
            {
                return Vector2.zero;
            }

            var cameraPosition = camera.transform.position;
            return new Vector2(cameraPosition.x, cameraPosition.y);
        }

        private void CollectSightings(RoomModule room, Vector2 canvasSize)
        {
            var camera = Camera.main;
            if (camera == null || room == null)
            {
                return;
            }

            var roomScene = room.gameObject.scene;
            var deaths = Object.FindObjectsByType<EnemyDeath>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (var i = 0; i < deaths.Length; i++)
            {
                var death = deaths[i];
                if (death == null || death.gameObject.scene != roomScene)
                {
                    continue;
                }

                var healthBehaviour = death.GetComponent<HealthBehaviour>();
                if (healthBehaviour == null || healthBehaviour.Health == null || healthBehaviour.Health.IsDead)
                {
                    continue;
                }

                var world = death.transform.position;
                var viewport = camera.WorldToViewportPoint(world);
                var screen = camera.WorldToScreenPoint(world);
                this.sightings.Add(new EnemySighting(
                    new Vector2(world.x, world.y),
                    viewport,
                    ScreenToCanvasCenter(screen, canvasSize)));
            }
        }

        private static RoomModule FindPlayerRoom()
        {
            var rooms = RoomModule.ActiveRooms;
            for (var i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                if (room != null && room.IsPlayerInside())
                {
                    return room;
                }
            }

            return null;
        }

        private static Vector2 ScreenToCanvasCenter(Vector3 screenPoint, Vector2 canvasSize)
        {
            var screenWidth = Screen.width;
            var screenHeight = Screen.height;
            if (screenWidth <= 0 || screenHeight <= 0)
            {
                return Vector2.zero;
            }

            return new Vector2(
                ((screenPoint.x / screenWidth) - 0.5f) * canvasSize.x,
                ((screenPoint.y / screenHeight) - 0.5f) * canvasSize.y);
        }
    }
}

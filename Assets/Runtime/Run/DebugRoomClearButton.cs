using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Playtest helper: F6 instantly kills all <see cref="RoomClearTarget"/>s in the active room.
    /// </summary>
    public class DebugRoomClearButton : MonoBehaviour
    {
        [SerializeField]
        private RunController runController;

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f6Key.wasPressedThisFrame || this.runController == null)
            {
                return;
            }

            var room = this.runController.ActiveRoom;
            if (room == null)
            {
                return;
            }

            var targets = room.GetComponentsInChildren<RoomClearTarget>(true);
            for (var i = 0; i < targets.Length; i++)
            {
                var health = targets[i].GetComponent<HealthBehaviour>();
                if (health?.Health == null)
                {
                    continue;
                }

                var amount = health.Health.Current.Value;
                if (amount > 0f)
                {
                    health.Health.TakeDamage(null, amount, null);
                }
            }
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;

namespace WalldoffStudios.AimIndicatorsV2
{
    public class MoveJoystick : LerpingJoystick
    {
        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            JoystickUpdateDirection?.Invoke(Vector2.zero);
        }
    }
}

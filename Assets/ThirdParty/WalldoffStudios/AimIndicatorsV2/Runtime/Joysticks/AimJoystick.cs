using UnityEngine;
using UnityEngine.EventSystems;

namespace WalldoffStudios.AimIndicatorsV2
{
    public class AimJoystick : JoystickBase
    {
        public ToggleAim JoystickToggleAim;
        public Attack JoystickAttack;
        public delegate void ToggleAim(bool toggle);
        public delegate void Attack(Vector2 aimDir);

        private Vector3 previousAim;

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            JoystickToggleAim?.Invoke(true);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            JoystickToggleAim?.Invoke(false);

            if (timeHeldDown > 0.01f)
            {
                JoystickAttack?.Invoke(joystickDir);
                previousAim = joystickDir;
            }
            else
            {
                JoystickAttack?.Invoke(previousAim);
            }
            base.OnPointerUp(eventData);
        }
    }
}
